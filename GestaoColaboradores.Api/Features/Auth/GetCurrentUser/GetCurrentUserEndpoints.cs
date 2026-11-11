using System.Security.Claims;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Identity;

namespace GestaoColaboradores.Api.Features.Auth.GetCurrentUser;

/// <summary>Rota do usuário atual.</summary>
public static class GetCurrentUserEndpoints
{
    /// <summary>GET /api/v1/auth/me.</summary>
    public static RouteGroupBuilder MapGetCurrentUserEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/auth/me", async (ClaimsPrincipal user, GetCurrentUserQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(user, ct)).ToHttpResult())
            .AllowPendingPasswordChange()
            .WithName("GetCurrentUser")
            .WithTags("Autenticação")
            .WithSummary("Consultar usuário atual")
            .WithDescription("Dados do usuário autenticado, incluindo se a troca da senha inicial está pendente.")
            .Produces<CurrentUserResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        return v1;
    }
}
