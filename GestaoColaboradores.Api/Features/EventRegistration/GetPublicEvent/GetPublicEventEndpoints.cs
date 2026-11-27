using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.EventRegistration.GetPublicEvent;

/// <summary>Rota de inscrição em evento: consultar evento do link de inscrição (público).</summary>
public static class GetPublicEventEndpoints
{
    /// <summary>GET /api/v1/event-links/{code}.</summary>
    public static RouteGroupBuilder MapGetPublicEventEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/event-links/{code}", async (string code, GetPublicEventQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(code, ct)).ToHttpResult())
            .AllowAnonymous()
            .UsePublicTenantByEventLink()
            .WithName("GetPublicEvent")
            .WithTags("Inscrição em evento")
            .WithSummary("Consultar evento do link de inscrição (público)")
            .WithDescription("Sem login: nome, data e local do evento, empresa e a situação do link (Open, Expired ou Closed). Nenhum dado da equipe. Link inexistente retorna 404.")
            .Produces<PublicEventResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
