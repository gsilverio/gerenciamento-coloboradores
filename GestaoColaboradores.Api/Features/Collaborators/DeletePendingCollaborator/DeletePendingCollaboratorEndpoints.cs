using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Collaborators.DeletePendingCollaborator;

/// <summary>Rota de remoção de cadastro pendente.</summary>
public static class DeletePendingCollaboratorEndpoints
{
    /// <summary>DELETE /api/v1/collaborators/pending/{pendingId}.</summary>
    public static RouteGroupBuilder MapDeletePendingCollaboratorEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapDelete("/collaborators/pending/{pendingId:guid}", async (Guid pendingId, DeletePendingCollaboratorCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(pendingId, ct)).ToNoContentHttpResult())
            .WithName("DeletePendingCollaborator")
            .WithTags("Base de colaboradores")
            .WithSummary("Remover cadastro pendente")
            .WithDescription("Remove da base um cadastro importado que a pessoa ainda não concluiu. Alocações em eventos não mudam.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
