using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Features.TenantMembers.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.TenantMembers.ListTenantMembers;

/// <summary>Rota de listagem dos usuários da empresa ativa.</summary>
public static class ListTenantMembersEndpoints
{
    /// <summary>GET /api/v1/tenant/members.</summary>
    public static RouteGroupBuilder MapListTenantMembersEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/tenant/members", async ([AsParameters] ListTenantMembersQuery query, [AsParameters] PaginationRequest pagination,
                    ListTenantMembersQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(query, pagination, ct)).ToHttpResult())
            .RequireAuthorization(TenancyPolicies.TenantAdmin)
            .WithName("ListTenantMembers")
            .WithTags("Usuários da empresa")
            .WithSummary("Listar usuários da empresa")
            .WithDescription("Usuários da empresa ativa com papel e situação (Owner ou Admin), em ordem alfabética, com busca por e-mail.")
            .Produces<Page<TenantMemberResponse>>()
            .ProducesProblem(StatusCodes.Status403Forbidden);
        return v1;
    }
}
