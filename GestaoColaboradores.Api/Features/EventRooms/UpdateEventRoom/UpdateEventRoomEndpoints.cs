using GestaoColaboradores.Api.Features.EventRooms.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventRooms.UpdateEventRoom;

/// <summary>Rota de salas do evento: alterar sala.</summary>
public static class UpdateEventRoomEndpoints
{
    /// <summary>PUT /api/v1/events/{eventId}/rooms/{roomId}.</summary>
    public static RouteGroupBuilder MapUpdateEventRoomEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/events/{eventId:guid}/rooms/{roomId:guid}", async (Guid eventId, Guid roomId, UpdateEventRoomRequest request, UpdateEventRoomCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, roomId, request, ct)).ToHttpResult())
            .WithName("UpdateEventRoom")
            .WithTags("Salas do evento")
            .WithSummary("Alterar sala")
            .WithDescription("Altera dados e vagas. Se o número mudar, as pessoas da sala acompanham. Exige a versão observada (expectedVersion).")
            .Produces<EventRoomResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
