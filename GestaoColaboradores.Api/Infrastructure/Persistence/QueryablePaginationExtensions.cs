using GestaoColaboradores.Api.Common.Pagination;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>Paginação por offset sobre consultas EF já filtradas, ordenadas e projetadas pelo slice.</summary>
public static class QueryablePaginationExtensions
{
    /// <summary>
    /// Conta o recorte completo e materializa apenas a página solicitada.
    /// A consulta deve chegar com ordenação estável (desempate por <c>Id</c>).
    /// </summary>
    public static async Task<Page<T>> ToPageAsync<T>(this IQueryable<T> query, PaginationRequest request, CancellationToken cancellationToken)
    {
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip(request.Skip).Take(request.NormalizedPageSize).ToListAsync(cancellationToken);
        return new Page<T>(items, request.NormalizedPage, request.NormalizedPageSize, totalCount);
    }
}
