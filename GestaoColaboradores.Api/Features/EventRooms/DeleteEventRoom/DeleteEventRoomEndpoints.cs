using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventRooms.DeleteEventRoom;

/// <summary>Rota de salas do evento: excluir sala.</summary>
public static class DeleteEventRoomEndpoints
{
    /// <summary>DELETE /api/v1/events/{eventId}/rooms/{roomId}.</summary>
    public static RouteGroupBuilder MapDeleteEventRoomEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapDelete("/events/{eventId:guid}/rooms/{roomId:guid}", async (Guid eventId, Guid roomId, DeleteEventRoomCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, roomId, ct)).ToNoContentHttpResult())
            .WithName("DeleteEventRoom")
            .WithTags("Salas do evento")
            .WithSummary("Excluir sala")
            .WithDescription("Exclui a sala e suas vagas; as pessoas continuam no evento.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
