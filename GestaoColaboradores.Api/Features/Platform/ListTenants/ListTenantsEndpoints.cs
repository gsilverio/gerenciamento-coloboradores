using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Platform.ListTenants;

/// <summary>Rota de listagem de empresas.</summary>
public static class ListTenantsEndpoints
{
    /// <summary>GET /api/v1/platform/tenants.</summary>
    public static RouteGroupBuilder MapListTenantsEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/platform/tenants", async ([AsParameters] ListTenantsQuery query, [AsParameters] PaginationRequest pagination,
                    ListTenantsQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(query, pagination, ct)).ToHttpResult())
            .RequireAuthorization(TenancyPolicies.PlatformAdmin)
            .AllowWithoutTenant()
            .WithName("ListTenants")
            .WithTags("Plataforma")
            .WithSummary("Listar empresas")
            .WithDescription("Exclusivo do administrador da plataforma: empresas com situação e quantidade de usuários ativos.")
            .Produces<Page<PlatformTenantResponse>>()
            .ProducesProblem(StatusCodes.Status403Forbidden);
        return v1;
    }
}
