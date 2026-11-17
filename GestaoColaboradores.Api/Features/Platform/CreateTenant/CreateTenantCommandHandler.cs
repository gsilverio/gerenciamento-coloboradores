using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Roles;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Persistence.Seeds;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Platform.CreateTenant;

/// <summary>Primeiro Owner da empresa.</summary>
/// <param name="Email">E-mail. Se já existir, a pessoa só ganha o vínculo e continua com a senha que já usa.</param>
/// <param name="DisplayName">Nome de exibição (usuário novo).</param>
/// <param name="InitialPassword">Senha inicial com troca obrigatória (usuário novo).</param>
public sealed record CreateTenantOwnerRequest(string? Email, string? DisplayName, string? InitialPassword);

/// <summary>Nova empresa.</summary>
/// <param name="Name">Nome de exibição.</param>
/// <param name="Slug">Identificador público: minúsculas, números e hífen (3 a 40).</param>
/// <param name="Owner">Primeiro Owner.</param>
public sealed record CreateTenantRequest(string? Name, string? Slug, CreateTenantOwnerRequest? Owner);

/// <summary>
/// Cria uma empresa com o catálogo inicial de funções (cópia com IDs novos) e o primeiro Owner, numa única transação.
/// Exclusivo do administrador da plataforma, que grava esses dados por liberação explícita (não tem vínculo com a empresa nova).
/// </summary>
public sealed class CreateTenantCommandHandler(
    AppDbContext dbContext, TenantContext tenantContext, TenantMemberProvisioning provisioning, TimeProvider clock,
    ILogger<CreateTenantCommandHandler> logger)
{
    internal const string DuplicateSlug = "Já existe uma empresa com este identificador.";

    /// <summary>Valida e grava empresa, catálogo e Owner.</summary>
    public async Task<Result<PlatformTenantResponse>> HandleAsync(CreateTenantRequest request, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var created = Tenant.Create(request.Name, request.Slug, now);
        if (!created.IsSuccess)
            return Result<PlatformTenantResponse>.Failure(created.ErrorMessage!, created.ErrorStatusCode);
        if (request.Owner is not { } owner)
            return Result<PlatformTenantResponse>.Failure("Informe o primeiro responsável da empresa.", StatusCodes.Status400BadRequest);

        var tenant = created.Value;
        if (await dbContext.Tenants.AnyAsync(t => t.Slug == tenant.Slug, cancellationToken))
            return Result<PlatformTenantResponse>.Failure(DuplicateSlug, StatusCodes.Status409Conflict);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        dbContext.Tenants.Add(tenant);
        using (tenantContext.AllowPlatformWrites(tenant.Id))
        {
            foreach (var (name, description) in StaffRoleSeed.Catalog)
                dbContext.StaffRoles.Add(StaffRole.Create(tenant.Id, name, description, now).Value);
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
            {
                return Result<PlatformTenantResponse>.Failure(DuplicateSlug, StatusCodes.Status409Conflict);
            }

            var added = await provisioning.AddAsync(
                tenant.Id, new NewTenantMember(owner.Email, owner.DisplayName, owner.InitialPassword, TenantRole.Owner), cancellationToken);
            if (!added.IsSuccess)
                return Result<PlatformTenantResponse>.Failure(added.ErrorMessage!, added.ErrorStatusCode);
        }

        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Tenant {TenantId} criado pela plataforma", tenant.Id);
        return Result<PlatformTenantResponse>.Success(new PlatformTenantResponse(tenant.Id, tenant.Name, tenant.Slug, tenant.IsActive, 1, tenant.Version, tenant.CreatedAt));
    }
}
