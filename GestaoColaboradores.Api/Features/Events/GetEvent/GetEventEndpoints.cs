using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Events.GetEvent;

/// <summary>Rota de consulta de evento.</summary>
public static class GetEventEndpoints
{
    /// <summary>GET /api/v1/events/{eventId}.</summary>
    public static RouteGroupBuilder MapGetEventEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/events/{eventId:guid}", async (Guid eventId, GetEventQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, ct)).ToHttpResult())
            .WithName("GetEvent")
            .WithTags("Eventos")
            .WithSummary("Consultar evento")
            .WithDescription("Dados do evento com totais de salas, colaboradores e presença.")
            .Produces<EventResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
