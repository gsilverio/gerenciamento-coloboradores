using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Platform.ListPlatformUsers;

/// <summary>Filtros da listagem de usuários da plataforma.</summary>
/// <param name="Search">Trecho do e-mail.</param>
public sealed record ListPlatformUsersQuery(string? Search);

/// <summary>Lista todos os usuários com os vínculos em cada empresa (suporte da plataforma).</summary>
public sealed class ListPlatformUsersQueryHandler(AppDbContext dbContext, TimeProvider clock)
{
    /// <summary>Retorna a página em ordem alfabética de nome.</summary>
    public async Task<Result<Page<PlatformUserResponse>>> HandleAsync(ListPlatformUsersQuery query, PaginationRequest pagination, CancellationToken cancellationToken)
    {
        var users = dbContext.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // E-mail normalizado mantido pelo Identity (sem função do provedor).
            var term = query.Search.Trim().ToUpperInvariant();
            users = users.Where(user => user.NormalizedEmail!.Contains(term));
        }

        var page = await users.OrderBy(user => user.DisplayName).ThenBy(user => user.Id).ToPageAsync(pagination, cancellationToken);
        var items = await PlatformUserResponse.BuildAsync(dbContext, page.Items, clock.GetUtcNow(), cancellationToken);
        return Result<Page<PlatformUserResponse>>.Success(new Page<PlatformUserResponse>(items, page.PageNumber, page.PageSize, page.TotalCount));
    }
}
