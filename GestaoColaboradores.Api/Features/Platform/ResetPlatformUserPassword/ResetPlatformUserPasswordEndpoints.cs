using System.Security.Claims;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Platform.ResetPlatformUserPassword;

/// <summary>Rota de redefinição de senha pela plataforma.</summary>
public static class ResetPlatformUserPasswordEndpoints
{
    /// <summary>POST /api/v1/platform/users/{userId}/password-reset.</summary>
    public static RouteGroupBuilder MapResetPlatformUserPasswordEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/platform/users/{userId:guid}/password-reset", async (Guid userId, ResetPlatformUserPasswordRequest request,
                    ClaimsPrincipal principal, ResetPlatformUserPasswordCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(userId, request, principal, ct)).ToNoContentHttpResult())
            .RequireAuthorization(TenancyPolicies.PlatformAdmin)
            .AllowWithoutTenant()
            .WithName("ResetPlatformUserPassword")
            .WithTags("Plataforma")
            .WithSummary("Redefinir senha de usuário")
            .WithDescription("Exclusivo do administrador da plataforma: senha provisória para qualquer usuário (inclusive de várias empresas), " +
                             "com troca obrigatória no próximo acesso; encerra as sessões e desbloqueia o login. A própria senha é alterada pela troca de senha.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
