using GestaoColaboradores.Api.Features.EventRegistration.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Security;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.EventRegistration.RegisterByCpf;

/// <summary>Rota de inscrição em evento: inscrever-se no evento pelo CPF (público).</summary>
public static class RegisterByCpfEndpoints
{
    /// <summary>POST /api/v1/event-links/{code}/registrations.</summary>
    public static RouteGroupBuilder MapRegisterByCpfEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/event-links/{code}/registrations", async (string code, RegisterByCpfRequest request, RegisterByCpfCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(code, request, ct)).ToHttpResult())
            .AllowAnonymous()
            .UsePublicTenantByEventLink()
            .RequireRateLimiting(SecurityExtensions.PublicRegistrationRateLimitPolicy)
            .WithName("RegisterByCpf")
            .WithTags("Inscrição em evento")
            .WithSummary("Inscrever-se no evento pelo CPF (público)")
            .WithDescription("Sem login: inclui na equipe quem já tem cadastro no sistema, colocando-o na base da empresa do evento se ainda não estiver (aceite obrigatório). Favorito ocupa a primeira vaga entre as suas funções; os demais entram sem função, a confirmar. CPF sem cadastro devolve SignUpRequired sem gravar; CPF já no evento devolve AlreadyRegistered. Não devolve dados da pessoa. Link expirado ou inscrições encerradas retornam 409. Limitado por IP.")
            .Produces<EventRegistrationResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        return v1;
    }
}
