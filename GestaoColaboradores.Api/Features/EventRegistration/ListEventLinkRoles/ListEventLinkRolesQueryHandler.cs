using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Collaborators.Shared;

namespace GestaoColaboradores.Api.Features.EventRegistration.ListEventLinkRoles;

/// <summary>Funções da empresa do link do evento, para o cadastro completo feito pela inscrição.</summary>
public sealed class ListEventLinkRolesQueryHandler(SignUpRolesReader reader)
{
    /// <summary>Retorna a página em ordem alfabética.</summary>
    public async Task<Result<Page<SignUpRoleResponse>>> HandleAsync(PaginationRequest pagination, CancellationToken cancellationToken) =>
        Result<Page<SignUpRoleResponse>>.Success(await reader.ListAsync(pagination, cancellationToken));
}
