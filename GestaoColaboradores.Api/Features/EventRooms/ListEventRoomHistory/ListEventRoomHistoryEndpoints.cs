using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventRooms.ListEventRoomHistory;

/// <summary>Rota do histórico da sala.</summary>
public static class ListEventRoomHistoryEndpoints
{
    /// <summary>GET /api/v1/events/{eventId}/rooms/{roomId}/history.</summary>
    public static RouteGroupBuilder MapListEventRoomHistoryEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/events/{eventId:guid}/rooms/{roomId:guid}/history", async (Guid eventId, Guid roomId, [AsParameters] PaginationRequest pagination,
                    ListEventRoomHistoryQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, roomId, pagination, ct)).ToHttpResult())
            .WithName("ListEventRoomHistory")
            .WithTags("Salas do evento")
            .WithSummary("Histórico da sala")
            .WithDescription("Tudo o que mudou na sala depois de criada: dados e vagas da sala, entrada e saída de pessoas e mudanças de função, presença, alocação, " +
                             "observação, nome e CPF de quem está nela. Do mais recente ao mais antigo.")
            .Produces<Page<RoomHistoryEntryResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
