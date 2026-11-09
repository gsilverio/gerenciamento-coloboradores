using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Events.ListEvents;

/// <summary>Rota de listagem de eventos.</summary>
public static class ListEventsEndpoints
{
    /// <summary>GET /api/v1/events.</summary>
    public static RouteGroupBuilder MapListEventsEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/events", async ([AsParameters] ListEventsQuery query, [AsParameters] PaginationRequest pagination,
                    ListEventsQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(query, pagination, ct)).ToHttpResult())
            .WithName("ListEvents")
            .WithTags("Eventos")
            .WithSummary("Listar eventos")
            .WithDescription("Lista paginada de eventos (mais recentes primeiro), com totais de salas (distintas), colaboradores e presença.")
            .Produces<Page<EventResponse>>();
        return v1;
    }
}
