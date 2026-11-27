using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Collaborators.SetCollaboratorFavorite;

/// <summary>Rota de favoritos da base.</summary>
public static class SetCollaboratorFavoriteEndpoints
{
    /// <summary>PUT /api/v1/collaborators/{collaboratorId}/favorite.</summary>
    public static RouteGroupBuilder MapSetCollaboratorFavoriteEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/collaborators/{collaboratorId:guid}/favorite", async (Guid collaboratorId, SetCollaboratorFavoriteRequest request,
                    SetCollaboratorFavoriteCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(collaboratorId, request, ct)).ToNoContentHttpResult())
            .WithName("SetCollaboratorFavorite")
            .WithTags("Base de colaboradores")
            .WithSummary("Marcar ou desmarcar favorito")
            .WithDescription("Favoritos da empresa são alocados automaticamente ao se inscreverem pelo link do evento, na primeira função de interesse com vaga. " +
                             "Idempotente; não altera inscrições já feitas.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
