using GestaoColaboradores.Api.Features.Auth.Shared;
using GestaoColaboradores.Api.Infrastructure.Security;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Auth.Login;

/// <summary>Rota de login.</summary>
public static class LoginEndpoints
{
    /// <summary>POST /api/v1/auth/login.</summary>
    public static RouteGroupBuilder MapLoginEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/auth/login", async (LoginRequest request, LoginCommandHandler handler, HttpResponse response, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToTokenHttpResult(response))
            .AllowAnonymous()
            .AllowWithoutTenant()
            .RequireRateLimiting(SecurityExtensions.AuthRateLimitPolicy)
            .WithName("Login")
            .WithTags("Autenticação")
            .WithSummary("Entrar")
            .WithDescription("Valida e-mail e senha. Devolve o access token no corpo e grava o refresh token em cookie HttpOnly. " +
                             "Após 5 falhas seguidas a conta fica bloqueada por 15 minutos; todas as falhas têm a mesma resposta.")
            .Produces<AuthTokenResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        return v1;
    }
}
