using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Collaborators.Shared;

namespace GestaoColaboradores.Api.Features.Collaborators.ListSignUpRoles;

/// <summary>Lista as funções do catálogo para o "Trabalhe Conosco".</summary>
public sealed class ListSignUpRolesQueryHandler(SignUpRolesReader reader)
{
    /// <summary>Retorna a página em ordem alfabética.</summary>
    public async Task<Result<Page<SignUpRoleResponse>>> HandleAsync(PaginationRequest pagination, CancellationToken cancellationToken) =>
        Result<Page<SignUpRoleResponse>>.Success(await reader.ListAsync(pagination, cancellationToken));
}
