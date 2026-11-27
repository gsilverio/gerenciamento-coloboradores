using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Roles.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Roles.DeleteRole;

/// <summary>Exclui uma função que não está em uso em nenhum evento.</summary>
public sealed class DeleteRoleCommandHandler(AppDbContext dbContext, ILogger<DeleteRoleCommandHandler> logger)
{
    /// <summary>Remove a função ou retorna 409 se houver alocações usando-a.</summary>
    public async Task<Result<Unit>> HandleAsync(Guid roleId, CancellationToken cancellationToken)
    {
        var role = await dbContext.StaffRoles.SingleOrDefaultAsync(r => r.Id == roleId, cancellationToken);
        if (role is null)
            return Result<Unit>.Failure(StaffRoleMessages.NotFound, 404);
        if (await dbContext.EventStaffMembers.AnyAsync(s => s.RoleId == roleId, cancellationToken))
            return Result<Unit>.Failure("A função está em uso por colaboradores de eventos. Altere a função deles antes de excluí-la.", 409);

        if (await dbContext.EventRoomPositions.AnyAsync(p => p.RoleId == roleId, cancellationToken)
            || await dbContext.EventPositions.AnyAsync(p => p.RoleId == roleId, cancellationToken))
            return Result<Unit>.Failure("A função tem vagas em eventos. Retire essas vagas antes de excluí-la.", 409);

        dbContext.StaffRoles.Remove(role);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Função {RoleId} excluída", roleId);
        return Result<Unit>.Success(Unit.Value);
    }
}
