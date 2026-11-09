using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventStaff.ListEventStaffRooms;

/// <summary>Rota das salas usadas no evento.</summary>
public static class ListEventStaffRoomsEndpoints
{
    /// <summary>GET /api/v1/events/{eventId}/staff/rooms.</summary>
    public static RouteGroupBuilder MapListEventStaffRoomsEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/events/{eventId:guid}/staff/rooms", async (Guid eventId, [AsParameters] PaginationRequest pagination,
                    ListEventStaffRoomsQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, pagination, ct)).ToHttpResult())
            .WithName("ListEventStaffRooms")
            .WithTags("Colaboradores do evento")
            .WithSummary("Listar salas usadas no evento")
            .WithDescription("Salas distintas informadas nos colaboradores do evento, com a quantidade de colaboradores em cada uma.")
            .Produces<Page<EventStaffRoomResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
