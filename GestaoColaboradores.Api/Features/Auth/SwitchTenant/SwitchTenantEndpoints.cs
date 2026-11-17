using System.Security.Claims;
using GestaoColaboradores.Api.Features.Auth.Shared;
using GestaoColaboradores.Api.Infrastructure.Security;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Auth.SwitchTenant;

/// <summary>Rota de troca do tenant ativo.</summary>
public static class SwitchTenantEndpoints
{
    /// <summary>POST /api/v1/auth/switch-tenant.</summary>
    public static RouteGroupBuilder MapSwitchTenantEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/auth/switch-tenant", async (SwitchTenantRequest request, ClaimsPrincipal user, HttpResponse response,
                    SwitchTenantCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, user, ct)).ToTokenHttpResult(response))
            .AllowWithoutTenant()
            .RequireRateLimiting(SecurityExtensions.AuthRateLimitPolicy)
            .WithName("SwitchTenant")
            .WithTags("Autenticação")
            .WithSummary("Trocar de empresa")
            .WithDescription("Escolhe a empresa (tenant) ativa da sessão entre as que o usuário acessa (lista em `GET /api/v1/auth/me`). " +
                             "Devolve novo access token e substitui o cookie de renovação; empresa sem acesso responde 403.")
            .Produces<AuthTokenResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        return v1;
    }
}
