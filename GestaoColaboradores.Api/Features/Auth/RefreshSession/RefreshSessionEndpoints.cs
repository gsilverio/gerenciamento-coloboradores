using GestaoColaboradores.Api.Features.Auth.Shared;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Security;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Auth.RefreshSession;

/// <summary>Rota de renovação da sessão.</summary>
public static class RefreshSessionEndpoints
{
    /// <summary>POST /api/v1/auth/refresh.</summary>
    public static RouteGroupBuilder MapRefreshSessionEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/auth/refresh", async (RefreshSessionRequest? body, HttpRequest request, HttpResponse response,
                    RefreshSessionCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(RefreshTokenCookie.Read(request), body, ct)).ToTokenHttpResult(response))
            .AllowAnonymous()
            .AllowWithoutTenant()
            .AllowPendingPasswordChange()
            .RequireRateLimiting(SecurityExtensions.AuthRateLimitPolicy)
            .WithName("RefreshSession")
            .WithTags("Autenticação")
            .WithSummary("Renovar sessão")
            .WithDescription("Usa o refresh token do cookie HttpOnly (enviado automaticamente pelo navegador) para emitir um novo access token " +
                             "e substituir o cookie. Corpo opcional `{ tenantId }` com o tenant da aba; sem acesso a ele, a sessão volta sem tenant. " +
                             "Em falha, o cookie é removido e é preciso entrar novamente.")
            .Produces<AuthTokenResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        return v1;
    }
}
