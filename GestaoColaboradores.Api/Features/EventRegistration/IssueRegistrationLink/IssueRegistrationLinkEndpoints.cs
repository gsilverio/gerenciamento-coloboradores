using GestaoColaboradores.Api.Features.EventRegistration.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventRegistration.IssueRegistrationLink;

/// <summary>Rota de geração e renovação do link de inscrição.</summary>
public static class IssueRegistrationLinkEndpoints
{
    /// <summary>POST /api/v1/events/{eventId}/registration/link.</summary>
    public static RouteGroupBuilder MapIssueRegistrationLinkEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/events/{eventId:guid}/registration/link", async (Guid eventId, IssueRegistrationLinkRequest request,
                    IssueRegistrationLinkCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, request, ct)).ToHttpResult())
            .WithName("IssueRegistrationLink")
            .WithTags("Inscrição em evento")
            .WithSummary("Gerar ou renovar link de inscrição")
            .WithDescription("keepCode=false gera um link novo e invalida o anterior; keepCode=true renova o prazo do atual. Vale 7 dias, sem passar do dia do evento. " +
                             "Exige a versão observada do evento (expectedVersion).")
            .Produces<EventRegistrationLinkResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
