using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Platform.ListPlatformUsers;

/// <summary>Rota de listagem de usuários pela plataforma.</summary>
public static class ListPlatformUsersEndpoints
{
    /// <summary>GET /api/v1/platform/users.</summary>
    public static RouteGroupBuilder MapListPlatformUsersEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/platform/users", async ([AsParameters] ListPlatformUsersQuery query, [AsParameters] PaginationRequest pagination,
                    ListPlatformUsersQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(query, pagination, ct)).ToHttpResult())
            .RequireAuthorization(TenancyPolicies.PlatformAdmin)
            .AllowWithoutTenant()
            .WithName("ListPlatformUsers")
            .WithTags("Plataforma")
            .WithSummary("Listar usuários")
            .WithDescription("Exclusivo do administrador da plataforma: todos os usuários com situação e vínculos em cada empresa, em ordem de nome, " +
                             "com busca por e-mail.")
            .Produces<Page<PlatformUserResponse>>()
            .ProducesProblem(StatusCodes.Status403Forbidden);
        return v1;
    }
}
