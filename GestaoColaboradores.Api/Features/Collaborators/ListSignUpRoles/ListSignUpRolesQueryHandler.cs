using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.ListSignUpRoles;

/// <summary>Função oferecida no formulário público (apenas identificador e nome).</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Name">Nome.</param>
public sealed record SignUpRoleResponse(Guid Id, string Name);

/// <summary>Lista as funções do catálogo para o "Trabalhe Conosco", sem descrição nem contagens internas.</summary>
public sealed class ListSignUpRolesQueryHandler(AppDbContext dbContext)
{
    /// <summary>Retorna a página em ordem alfabética.</summary>
    public async Task<Result<Page<SignUpRoleResponse>>> HandleAsync(PaginationRequest pagination, CancellationToken cancellationToken)
    {
        var page = await dbContext.StaffRoles.AsNoTracking()
            .OrderBy(r => r.NormalizedName).ThenBy(r => r.Id)
            .Select(r => new SignUpRoleResponse(r.Id, r.Name))
            .ToPageAsync(pagination, cancellationToken);
        return Result<Page<SignUpRoleResponse>>.Success(page);
    }
}
