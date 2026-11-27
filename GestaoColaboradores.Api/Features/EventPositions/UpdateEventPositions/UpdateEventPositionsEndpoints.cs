using GestaoColaboradores.Api.Features.EventPositions.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventPositions.UpdateEventPositions;

/// <summary>Rota de vagas sem sala: definir vagas sem sala.</summary>
public static class UpdateEventPositionsEndpoints
{
    /// <summary>PUT /api/v1/events/{eventId}/positions.</summary>
    public static RouteGroupBuilder MapUpdateEventPositionsEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/events/{eventId:guid}/positions", async (Guid eventId, UpdateEventPositionsRequest request, UpdateEventPositionsCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, request, ct)).ToHttpResult())
            .WithName("UpdateEventPositions")
            .WithTags("Vagas do evento")
            .WithSummary("Definir vagas sem sala")
            .WithDescription("Substitui a lista de vagas sem sala. Exige a versão observada do evento (expectedVersion); desatualizada retorna 409.")
            .Produces<EventPositionsResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
