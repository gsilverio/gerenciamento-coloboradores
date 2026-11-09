using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Roles.DeleteRole;

/// <summary>Rota de exclusão de função.</summary>
public static class DeleteRoleEndpoints
{
    /// <summary>DELETE /api/v1/roles/{roleId}.</summary>
    public static RouteGroupBuilder MapDeleteRoleEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapDelete("/roles/{roleId:guid}", async (Guid roleId, DeleteRoleCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(roleId, ct)).ToNoContentHttpResult())
            .WithName("DeleteRole")
            .WithTags("Funções")
            .WithSummary("Excluir função")
            .WithDescription("Exclui uma função sem alocações em eventos; caso contrário retorna 409.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
