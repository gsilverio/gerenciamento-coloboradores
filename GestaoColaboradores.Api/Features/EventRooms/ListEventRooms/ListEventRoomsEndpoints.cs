using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Features.EventRooms.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventRooms.ListEventRooms;

/// <summary>Rota de salas do evento: listar salas do evento.</summary>
public static class ListEventRoomsEndpoints
{
    /// <summary>GET /api/v1/events/{eventId}/rooms.</summary>
    public static RouteGroupBuilder MapListEventRoomsEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/events/{eventId:guid}/rooms", async (Guid eventId, [AsParameters] ListEventRoomsQuery query, [AsParameters] PaginationRequest pagination,
                    ListEventRoomsQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, query, pagination, ct)).ToHttpResult())
            .WithName("ListEventRooms")
            .WithTags("Salas do evento")
            .WithSummary("Listar salas do evento")
            .WithDescription("Salas cadastradas com vagas por função, quantas estão preenchidas e as pessoas de cada sala; busca pelo número.")
            .Produces<Page<EventRoomResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
