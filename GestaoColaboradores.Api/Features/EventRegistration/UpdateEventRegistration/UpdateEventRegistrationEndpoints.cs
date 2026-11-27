using GestaoColaboradores.Api.Features.EventRegistration.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventRegistration.UpdateEventRegistration;

/// <summary>Rota de inscrição em evento: liberar ou encerrar inscrições do evento.</summary>
public static class UpdateEventRegistrationEndpoints
{
    /// <summary>PUT /api/v1/events/{eventId}/registration.</summary>
    public static RouteGroupBuilder MapUpdateEventRegistrationEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/events/{eventId:guid}/registration", async (Guid eventId, UpdateEventRegistrationRequest request, UpdateEventRegistrationCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, request, ct)).ToHttpResult())
            .WithName("UpdateEventRegistration")
            .WithTags("Inscrição em evento")
            .WithSummary("Liberar ou encerrar inscrições do evento")
            .WithDescription("Altera se o link aceita inscrições. Exige a versão observada do evento (expectedVersion); desatualizada retorna 409.")
            .Produces<EventRegistrationLinkResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
