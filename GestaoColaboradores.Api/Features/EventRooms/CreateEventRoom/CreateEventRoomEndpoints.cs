using GestaoColaboradores.Api.Features.EventRooms.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventRooms.CreateEventRoom;

/// <summary>Rota de salas do evento: cadastrar sala.</summary>
public static class CreateEventRoomEndpoints
{
    /// <summary>POST /api/v1/events/{eventId}/rooms.</summary>
    public static RouteGroupBuilder MapCreateEventRoomEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/events/{eventId:guid}/rooms", async (Guid eventId, EventRoomInput request, CreateEventRoomCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, request, ct)).ToCreatedHttpResult(r => $"/api/v1/events/{eventId}/rooms/{r.Id}"))
            .WithName("CreateEventRoom")
            .WithTags("Salas do evento")
            .WithSummary("Cadastrar sala")
            .WithDescription("Sem vagas informadas, a sala nasce com 1 Chefe de sala e 1 Fiscal de sala. Número repetido no evento retorna 409.")
            .Produces<EventRoomResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
