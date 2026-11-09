using GestaoColaboradores.Api.Features.Roles.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Roles.UpdateRole;

/// <summary>Rota de alteração de função.</summary>
public static class UpdateRoleEndpoints
{
    /// <summary>PUT /api/v1/roles/{roleId}.</summary>
    public static RouteGroupBuilder MapUpdateRoleEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/roles/{roleId:guid}", async (Guid roleId, UpdateRoleRequest request, UpdateRoleCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(roleId, request, ct)).ToHttpResult())
            .WithName("UpdateRole")
            .WithTags("Funções")
            .WithSummary("Alterar função")
            .WithDescription("Altera nome e descrição. Exige expectedVersion; versão desatualizada ou nome repetido retornam 409.")
            .Produces<StaffRoleResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
