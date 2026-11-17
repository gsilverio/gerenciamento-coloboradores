using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Platform.AddPlatformTenantMember;

/// <summary>Rota de inclusão de usuário em empresa pela plataforma.</summary>
public static class AddPlatformTenantMemberEndpoints
{
    /// <summary>POST /api/v1/platform/tenants/{tenantId}/members.</summary>
    public static RouteGroupBuilder MapAddPlatformTenantMemberEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/platform/tenants/{tenantId:guid}/members", async (Guid tenantId, AddPlatformTenantMemberRequest request,
                    AddPlatformTenantMemberCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(tenantId, request, ct)).ToCreatedHttpResult(_ => $"/api/v1/platform/tenants/{tenantId}"))
            .RequireAuthorization(TenancyPolicies.PlatformAdmin)
            .AllowWithoutTenant()
            .WithName("AddPlatformTenantMember")
            .WithTags("Plataforma")
            .WithSummary("Incluir usuário em uma empresa")
            .WithDescription("Exclusivo do administrador da plataforma (suporte): inclui usuário com qualquer papel na empresa informada. " +
                             "Mesmas regras de e-mail novo/existente de /tenant/members.")
            .Produces<PlatformTenantMemberResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
