using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Platform.UpdateTenant;

/// <summary>Nome e situação de uma empresa.</summary>
/// <param name="Name">Nome de exibição.</param>
/// <param name="IsActive">Falso bloqueia o acesso de todos à empresa e o "Trabalhe Conosco"; os dados ficam preservados.</param>
/// <param name="ExpectedVersion">Versão observada pelo cliente.</param>
public sealed record UpdateTenantRequest(string? Name, bool? IsActive, Guid ExpectedVersion);

/// <summary>Altera nome e situação de uma empresa pela plataforma. O identificador público (slug) não muda.</summary>
public sealed class UpdateTenantCommandHandler(AppDbContext dbContext, TimeProvider clock, ILogger<UpdateTenantCommandHandler> logger)
{
    /// <summary>Aplica a alteração respeitando a versão esperada.</summary>
    public async Task<Result<PlatformTenantResponse>> HandleAsync(Guid tenantId, UpdateTenantRequest request, CancellationToken cancellationToken)
    {
        if (request.IsActive is not { } isActive)
            return Result<PlatformTenantResponse>.Failure("Informe a situação da empresa.", StatusCodes.Status400BadRequest);

        var tenant = await dbContext.Tenants.SingleOrDefaultAsync(t => t.Id == tenantId, cancellationToken);
        if (tenant is null)
            return Result<PlatformTenantResponse>.Failure(PlatformMessages.TenantNotFound, StatusCodes.Status404NotFound);
        if (tenant.Version != request.ExpectedVersion)
            return Result<PlatformTenantResponse>.Failure(PlatformMessages.StaleVersion, StatusCodes.Status409Conflict);

        var updated = tenant.Update(request.Name, isActive, clock.GetUtcNow());
        if (!updated.IsSuccess)
            return Result<PlatformTenantResponse>.Failure(updated.ErrorMessage!, updated.ErrorStatusCode);
        if (updated.Value)
        {
            try
            {
                await dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                return Result<PlatformTenantResponse>.Failure(PlatformMessages.StaleVersion, StatusCodes.Status409Conflict);
            }

            logger.LogInformation("Tenant {TenantId} alterado pela plataforma, ativo {IsActive}", tenantId, isActive);
        }

        // Plataforma: contagem de vínculos fora do filtro de tenant (permitido em Features/Platform).
        var memberCount = await dbContext.TenantMemberships.AsNoTracking().IgnoreQueryFilters([AppDbContext.TenantFilter])
            .CountAsync(m => m.TenantId == tenantId && m.IsActive, cancellationToken);
        return Result<PlatformTenantResponse>.Success(
            new PlatformTenantResponse(tenant.Id, tenant.Name, tenant.Slug, tenant.IsActive, memberCount, tenant.Version, tenant.CreatedAt));
    }
}
