using GestaoColaboradores.Api.Features.EventPositions.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventPositions.GetEventPositions;

/// <summary>Rota de vagas sem sala: consultar vagas sem sala.</summary>
public static class GetEventPositionsEndpoints
{
    /// <summary>GET /api/v1/events/{eventId}/positions.</summary>
    public static RouteGroupBuilder MapGetEventPositionsEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/events/{eventId:guid}/positions", async (Guid eventId, GetEventPositionsQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, ct)).ToHttpResult())
            .WithName("GetEventPositions")
            .WithTags("Vagas do evento")
            .WithSummary("Consultar vagas sem sala")
            .WithDescription("Vagas por função do evento que não pertencem a salas e quantas estão preenchidas (pessoas com a função e sem sala).")
            .Produces<EventPositionsResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
