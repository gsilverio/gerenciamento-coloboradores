using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Platform.UpdateTenant;

/// <summary>Rota de alteração de empresa pela plataforma.</summary>
public static class UpdateTenantEndpoints
{
    /// <summary>PUT /api/v1/platform/tenants/{tenantId}.</summary>
    public static RouteGroupBuilder MapUpdateTenantEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/platform/tenants/{tenantId:guid}", async (Guid tenantId, UpdateTenantRequest request, UpdateTenantCommandHandler handler,
                    CancellationToken ct) => (await handler.HandleAsync(tenantId, request, ct)).ToHttpResult())
            .RequireAuthorization(TenancyPolicies.PlatformAdmin)
            .AllowWithoutTenant()
            .WithName("UpdateTenant")
            .WithTags("Plataforma")
            .WithSummary("Alterar empresa")
            .WithDescription("Exclusivo do administrador da plataforma: altera nome e situação. Empresa inativa não aceita acesso nem cadastro " +
                             "público, mas os dados ficam preservados; o identificador público não muda. Exige a versão observada (expectedVersion).")
            .Produces<PlatformTenantResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
