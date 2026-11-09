using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Features.Roles.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Roles.ListRoles;

/// <summary>Rota de listagem de funções.</summary>
public static class ListRolesEndpoints
{
    /// <summary>GET /api/v1/roles.</summary>
    public static RouteGroupBuilder MapListRolesEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/roles", async ([AsParameters] ListRolesQuery query, [AsParameters] PaginationRequest pagination,
                    ListRolesQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(query, pagination, ct)).ToHttpResult())
            .WithName("ListRoles")
            .WithTags("Funções")
            .WithSummary("Listar funções")
            .WithDescription("Lista paginada do catálogo de funções, em ordem alfabética, com a quantidade de alocações que usam cada uma.")
            .Produces<Page<StaffRoleResponse>>();
        return v1;
    }
}
