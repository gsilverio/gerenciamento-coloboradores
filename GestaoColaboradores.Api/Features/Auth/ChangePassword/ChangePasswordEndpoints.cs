using System.Security.Claims;
using GestaoColaboradores.Api.Features.Auth.Shared;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Security;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Auth.ChangePassword;

/// <summary>Rota de troca de senha.</summary>
public static class ChangePasswordEndpoints
{
    /// <summary>POST /api/v1/auth/change-password.</summary>
    public static RouteGroupBuilder MapChangePasswordEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/auth/change-password", async (ChangePasswordRequest request, ClaimsPrincipal user, HttpResponse response,
                    ChangePasswordCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, user, ct)).ToTokenHttpResult(response))
            .AllowPendingPasswordChange()
            .AllowWithoutTenant()
            .RequireRateLimiting(SecurityExtensions.AuthRateLimitPolicy)
            .WithName("ChangePassword")
            .WithTags("Autenticação")
            .WithSummary("Trocar senha")
            .WithDescription("Troca a própria senha (obrigatório no primeiro acesso). Encerra as outras sessões do usuário " +
                             "e devolve tokens novos para a sessão atual.")
            .Produces<AuthTokenResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        return v1;
    }
}
