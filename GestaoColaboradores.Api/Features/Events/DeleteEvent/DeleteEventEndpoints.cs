using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Events.DeleteEvent;

/// <summary>Rota de exclusão de evento.</summary>
public static class DeleteEventEndpoints
{
    /// <summary>DELETE /api/v1/events/{eventId}.</summary>
    public static RouteGroupBuilder MapDeleteEventEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapDelete("/events/{eventId:guid}", async (Guid eventId, DeleteEventCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, ct)).ToNoContentHttpResult())
            .WithName("DeleteEvent")
            .WithTags("Eventos")
            .WithSummary("Excluir evento")
            .WithDescription("Exclui um evento sem colaboradores alocados; caso contrário retorna 409.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
