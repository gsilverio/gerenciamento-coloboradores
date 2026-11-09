using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Roles.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Roles.UpdateRole;

/// <summary>Dados para alterar uma função.</summary>
/// <param name="Name">Nome.</param>
/// <param name="Description">Descrição.</param>
/// <param name="ExpectedVersion">Versão observada pelo cliente.</param>
public sealed record UpdateRoleRequest(string? Name, string? Description, Guid ExpectedVersion);

/// <summary>Altera uma função; o novo nome passa a valer em todas as alocações que a usam.</summary>
public sealed class UpdateRoleCommandHandler(AppDbContext dbContext, TimeProvider clock, ILogger<UpdateRoleCommandHandler> logger)
{
    /// <summary>Aplica a alteração respeitando versão e unicidade do nome.</summary>
    public async Task<Result<StaffRoleResponse>> HandleAsync(Guid roleId, UpdateRoleRequest request, CancellationToken cancellationToken)
    {
        var role = await dbContext.StaffRoles.SingleOrDefaultAsync(r => r.Id == roleId, cancellationToken);
        if (role is null)
            return Result<StaffRoleResponse>.Failure(StaffRoleMessages.NotFound, 404);
        if (role.Version != request.ExpectedVersion)
            return Result<StaffRoleResponse>.Failure(StaffRoleMessages.StaleVersion, 409);

        var updated = role.Update(request.Name, request.Description, clock.GetUtcNow());
        if (!updated.IsSuccess)
            return Result<StaffRoleResponse>.Failure(updated.ErrorMessage!, updated.ErrorStatusCode);
        if (await dbContext.StaffRoles.AnyAsync(r => r.Id != roleId && r.NormalizedName == role.NormalizedName, cancellationToken))
            return Result<StaffRoleResponse>.Failure(StaffRoleMessages.DuplicateName, 409);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<StaffRoleResponse>.Failure(StaffRoleMessages.StaleVersion, 409);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            return Result<StaffRoleResponse>.Failure(StaffRoleMessages.DuplicateName, 409);
        }

        logger.LogInformation("Função {RoleId} alterada", roleId);
        var response = await StaffRoleResponse.FindAsync(dbContext, roleId, cancellationToken);
        return Result<StaffRoleResponse>.Success(response!);
    }
}
