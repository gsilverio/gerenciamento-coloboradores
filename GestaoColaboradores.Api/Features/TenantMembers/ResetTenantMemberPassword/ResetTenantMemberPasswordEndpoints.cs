using System.Security.Claims;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.TenantMembers.ResetTenantMemberPassword;

/// <summary>Rota de redefinição de senha de usuário da empresa ativa.</summary>
public static class ResetTenantMemberPasswordEndpoints
{
    /// <summary>POST /api/v1/tenant/members/{membershipId}/password-reset.</summary>
    public static RouteGroupBuilder MapResetTenantMemberPasswordEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/tenant/members/{membershipId:guid}/password-reset", async (Guid membershipId, ResetTenantMemberPasswordRequest request,
                    ClaimsPrincipal principal, ResetTenantMemberPasswordCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(membershipId, request, principal, ct)).ToNoContentHttpResult())
            .RequireAuthorization(TenancyPolicies.TenantAdmin)
            .WithName("ResetTenantMemberPassword")
            .WithTags("Usuários da empresa")
            .WithSummary("Redefinir senha de usuário da empresa")
            .WithDescription("Define uma senha provisória, com troca obrigatória no próximo acesso, encerra as sessões do usuário e desbloqueia o login. " +
                             "Só para usuário que pertence exclusivamente à empresa ativa (a senha vale para todas as empresas); nos demais casos " +
                             "responde 403 e a redefinição fica com o administrador da plataforma. Owner redefine de qualquer papel; Admin só de Member. " +
                             "A própria senha é alterada pela troca de senha.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
