using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Features.EventRegistration.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Security;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.EventRegistration.RegisterWithSignUp;

/// <summary>Rota de inscrição em evento: cadastrar-se e inscrever-se no evento (público).</summary>
public static class RegisterWithSignUpEndpoints
{
    /// <summary>POST /api/v1/event-links/{code}/sign-up.</summary>
    public static RouteGroupBuilder MapRegisterWithSignUpEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/event-links/{code}/sign-up", async (string code, SignUpCollaboratorRequest request, RegisterWithSignUpCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(code, request, ct)).ToHttpResult())
            .AllowAnonymous()
            .UsePublicTenantByEventLink()
            .RequireRateLimiting(SecurityExtensions.PublicRegistrationRateLimitPolicy)
            .WithName("RegisterWithSignUp")
            .WithTags("Inscrição em evento")
            .WithSummary("Cadastrar-se e inscrever-se no evento (público)")
            .WithDescription("Sem login: grava o cadastro na base da empresa (mesmas regras do Trabalhe Conosco) e a inscrição no evento juntos. CPF que já está na base só é inscrito, sem alterar dados. Link expirado ou inscrições encerradas retornam 409. Limitado por IP.")
            .Produces<EventRegistrationResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        return v1;
    }
}
