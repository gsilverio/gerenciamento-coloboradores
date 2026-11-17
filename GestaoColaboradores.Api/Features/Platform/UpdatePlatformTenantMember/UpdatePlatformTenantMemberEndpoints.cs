using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Platform.UpdatePlatformTenantMember;

/// <summary>Rota de alteração de vínculo pela plataforma.</summary>
public static class UpdatePlatformTenantMemberEndpoints
{
    /// <summary>PUT /api/v1/platform/tenants/{tenantId}/members/{membershipId}.</summary>
    public static RouteGroupBuilder MapUpdatePlatformTenantMemberEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/platform/tenants/{tenantId:guid}/members/{membershipId:guid}", async (Guid tenantId, Guid membershipId,
                    UpdatePlatformTenantMemberRequest request, UpdatePlatformTenantMemberCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(tenantId, membershipId, request, ct)).ToHttpResult())
            .RequireAuthorization(TenancyPolicies.PlatformAdmin)
            .AllowWithoutTenant()
            .WithName("UpdatePlatformTenantMember")
            .WithTags("Plataforma")
            .WithSummary("Alterar vínculo de usuário com empresa")
            .WithDescription("Exclusivo do administrador da plataforma (suporte): papel e situação de um vínculo em qualquer empresa. A empresa " +
                             "precisa manter um responsável ativo (409). Exige a versão observada do vínculo (expectedVersion).")
            .Produces<PlatformMembershipResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
