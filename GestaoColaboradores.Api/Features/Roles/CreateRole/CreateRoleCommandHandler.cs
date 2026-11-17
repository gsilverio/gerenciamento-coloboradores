using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Roles;
using GestaoColaboradores.Api.Features.Roles.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Roles.CreateRole;

/// <summary>Dados para cadastrar uma função.</summary>
/// <param name="Name">Nome (ex.: "Ledor – Inglês").</param>
/// <param name="Description">Descrição opcional.</param>
public sealed record CreateRoleRequest(string? Name, string? Description);

/// <summary>Cadastra uma função no catálogo.</summary>
public sealed class CreateRoleCommandHandler(AppDbContext dbContext, ITenantContext tenantContext, TimeProvider clock, ILogger<CreateRoleCommandHandler> logger)
{
    /// <summary>Valida unicidade do nome e persiste.</summary>
    public async Task<Result<StaffRoleResponse>> HandleAsync(CreateRoleRequest request, CancellationToken cancellationToken)
    {
        var created = StaffRole.Create(tenantContext.RequireTenantId(), request.Name, request.Description, clock.GetUtcNow());
        if (!created.IsSuccess)
            return Result<StaffRoleResponse>.Failure(created.ErrorMessage!, created.ErrorStatusCode);

        var role = created.Value;
        if (await dbContext.StaffRoles.AnyAsync(r => r.NormalizedName == role.NormalizedName, cancellationToken))
            return Result<StaffRoleResponse>.Failure(StaffRoleMessages.DuplicateName, 409);

        dbContext.StaffRoles.Add(role);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            return Result<StaffRoleResponse>.Failure(StaffRoleMessages.DuplicateName, 409);
        }

        logger.LogInformation("Função {RoleId} cadastrada", role.Id);
        return Result<StaffRoleResponse>.Success(new StaffRoleResponse(role.Id, role.Name, role.Description, role.Version, 0));
    }
}
