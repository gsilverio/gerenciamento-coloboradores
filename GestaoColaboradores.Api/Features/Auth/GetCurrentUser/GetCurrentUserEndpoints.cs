using System.Security.Claims;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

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
            .AllowWithoutTenant()
            .WithName("GetCurrentUser")
            .WithTags("Autenticação")
            .WithSummary("Consultar usuário atual")
            .WithDescription("Dados do usuário autenticado: troca da senha inicial pendente, administrador da plataforma, " +
                             "empresa (tenant) ativa e empresas que ele acessa.")
            .Produces<CurrentUserResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        return v1;
    }
}
