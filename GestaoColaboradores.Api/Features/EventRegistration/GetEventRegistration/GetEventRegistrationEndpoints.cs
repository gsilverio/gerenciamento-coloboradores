using GestaoColaboradores.Api.Features.EventRegistration.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventRegistration.GetEventRegistration;

/// <summary>Rota de inscrição em evento: consultar link de inscrição do evento.</summary>
public static class GetEventRegistrationEndpoints
{
    /// <summary>GET /api/v1/events/{eventId}/registration.</summary>
    public static RouteGroupBuilder MapGetEventRegistrationEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/events/{eventId:guid}/registration", async (Guid eventId, GetEventRegistrationQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, ct)).ToHttpResult())
            .WithName("GetEventRegistration")
            .WithTags("Inscrição em evento")
            .WithSummary("Consultar link de inscrição do evento")
            .WithDescription("Código do link público e situação das inscrições.")
            .Produces<EventRegistrationLinkResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
