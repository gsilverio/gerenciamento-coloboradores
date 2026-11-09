using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Features.Roles.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Roles.ListRoles;

/// <summary>Filtros da listagem de funções.</summary>
/// <param name="Search">Trecho do nome (sem diferenciar acentos/caixa).</param>
public sealed record ListRolesQuery(string? Search);

/// <summary>Lista o catálogo de funções em ordem alfabética.</summary>
public sealed class ListRolesQueryHandler(AppDbContext dbContext)
{
    /// <summary>Retorna a página solicitada.</summary>
    public async Task<Result<Page<StaffRoleResponse>>> HandleAsync(ListRolesQuery query, PaginationRequest pagination, CancellationToken cancellationToken)
    {
        var roles = dbContext.StaffRoles.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = SearchText.Normalize(query.Search);
            roles = roles.Where(r => r.NormalizedName.Contains(term));
        }

        var ordered = roles.OrderBy(r => r.NormalizedName).ThenBy(r => r.Id);
        var page = await StaffRoleResponse.Project(ordered, dbContext.EventStaffMembers.AsNoTracking()).ToPageAsync(pagination, cancellationToken);
        return Result<Page<StaffRoleResponse>>.Success(page);
    }
}
