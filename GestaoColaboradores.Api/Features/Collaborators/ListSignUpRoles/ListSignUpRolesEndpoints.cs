using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Collaborators.ListSignUpRoles;

/// <summary>Rota pública das funções do "Trabalhe Conosco".</summary>
public static class ListSignUpRolesEndpoints
{
    /// <summary>GET /api/v1/sign-up-links/{code}/roles.</summary>
    public static RouteGroupBuilder MapListSignUpRolesEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/sign-up-links/{code}/roles", async (string code, [AsParameters] PaginationRequest pagination, ListSignUpRolesQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(pagination, ct)).ToHttpResult())
            .AllowAnonymous()
            .UsePublicTenantBySignUpLink()
            .WithName("ListSignUpRoles")
            .WithTags("Base de colaboradores")
            .WithSummary("Listar funções para o cadastro público")
            .WithDescription("Lista paginada (sem login) com identificador e nome das funções da empresa do link, para o campo \"função de interesse\" do Trabalhe Conosco. " +
                             "Código inexistente ou de empresa inativa retorna 404.")
            .Produces<Page<SignUpRoleResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
