using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.TenantMembers.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.TenantMembers.ListTenantMembers;

/// <summary>Filtros da listagem de usuários da empresa.</summary>
/// <param name="Search">Trecho do e-mail.</param>
public sealed record ListTenantMembersQuery(string? Search);

/// <summary>Lista os usuários da empresa ativa (o filtro de tenant restringe os vínculos).</summary>
public sealed class ListTenantMembersQueryHandler(AppDbContext dbContext)
{
    /// <summary>Retorna a página em ordem alfabética.</summary>
    public async Task<Result<Page<TenantMemberResponse>>> HandleAsync(ListTenantMembersQuery query, PaginationRequest pagination, CancellationToken cancellationToken)
    {
        var rows = TenantMemberResponse.Rows(dbContext);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // E-mail normalizado mantido pelo Identity (sem função do provedor).
            var term = query.Search.Trim().ToUpperInvariant();
            rows = rows.Where(row => row.User.NormalizedEmail!.Contains(term));
        }

        var page = await rows
            .OrderBy(row => row.User.DisplayName).ThenBy(row => row.Membership.Id)
            .Select(TenantMemberResponse.Projection)
            .ToPageAsync(pagination, cancellationToken);
        return Result<Page<TenantMemberResponse>>.Success(page);
    }
}
