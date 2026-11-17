using System.Security.Claims;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Security;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Auth.Logout;

/// <summary>Rota de logout.</summary>
public static class LogoutEndpoints
{
    /// <summary>POST /api/v1/auth/logout.</summary>
    public static RouteGroupBuilder MapLogoutEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/auth/logout", async (HttpRequest request, HttpResponse response, ClaimsPrincipal user, LogoutCommandHandler handler, CancellationToken ct) =>
            {
                var result = await handler.HandleAsync(RefreshTokenCookie.Read(request), user, ct);
                RefreshTokenCookie.Delete(response);
                return result.ToNoContentHttpResult();
            })
            .AllowAnonymous()
            .AllowWithoutTenant()
            .AllowPendingPasswordChange()
            .RequireRateLimiting(SecurityExtensions.AuthRateLimitPolicy)
            .WithName("Logout")
            .WithTags("Autenticação")
            .WithSummary("Sair")
            .WithDescription("Remove o cookie de renovação e revoga todas as sessões do usuário (refresh tokens). " +
                             "Funciona mesmo com o access token expirado; sempre responde 204.")
            .Produces(StatusCodes.Status204NoContent);
        return v1;
    }
}
