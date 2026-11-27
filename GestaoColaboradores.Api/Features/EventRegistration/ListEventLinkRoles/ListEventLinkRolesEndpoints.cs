using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.EventRegistration.ListEventLinkRoles;

/// <summary>Rota pública das funções no link de inscrição do evento.</summary>
public static class ListEventLinkRolesEndpoints
{
    /// <summary>GET /api/v1/event-links/{code}/roles.</summary>
    public static RouteGroupBuilder MapListEventLinkRolesEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/event-links/{code}/roles", async (string code, [AsParameters] PaginationRequest pagination, ListEventLinkRolesQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(pagination, ct)).ToHttpResult())
            .AllowAnonymous()
            .UsePublicTenantByEventLink()
            .WithName("ListEventLinkRoles")
            .WithTags("Inscrição em evento")
            .WithSummary("Listar funções para o cadastro pelo link do evento")
            .WithDescription("Lista paginada (sem login) com identificador e nome das funções da empresa do evento, para as funções de interesse do cadastro completo. " +
                             "Link inexistente retorna 404.")
            .Produces<Page<SignUpRoleResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
