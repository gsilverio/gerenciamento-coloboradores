using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Collaborators.ListSignUpRoles;

/// <summary>Rota pública das funções do "Trabalhe Conosco".</summary>
public static class ListSignUpRolesEndpoints
{
    /// <summary>GET /api/v1/collaborators/sign-up/roles.</summary>
    public static RouteGroupBuilder MapListSignUpRolesEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/collaborators/sign-up/roles", async ([AsParameters] PaginationRequest pagination, ListSignUpRolesQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(pagination, ct)).ToHttpResult())
            .AllowAnonymous()
            .WithName("ListSignUpRoles")
            .WithTags("Base de colaboradores")
            .WithSummary("Listar funções para o cadastro público")
            .WithDescription("Lista paginada (sem login) com identificador e nome das funções, para o campo \"função de interesse\" do Trabalhe Conosco.")
            .Produces<Page<SignUpRoleResponse>>();
        return v1;
    }
}
