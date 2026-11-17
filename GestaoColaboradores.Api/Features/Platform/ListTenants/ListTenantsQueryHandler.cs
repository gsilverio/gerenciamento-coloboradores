using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Platform.ListTenants;

/// <summary>Filtros da listagem de empresas.</summary>
/// <param name="Search">Trecho do identificador público (slug).</param>
public sealed record ListTenantsQuery(string? Search);

/// <summary>Lista as empresas para o administrador da plataforma.</summary>
public sealed class ListTenantsQueryHandler(AppDbContext dbContext)
{
    /// <summary>Retorna a página em ordem de nome.</summary>
    public async Task<Result<Page<PlatformTenantResponse>>> HandleAsync(ListTenantsQuery query, PaginationRequest pagination, CancellationToken cancellationToken)
    {
        var tenants = dbContext.Tenants.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            tenants = tenants.Where(t => t.Slug.Contains(term));
        }

        // Plataforma: contagem de vínculos de todas as empresas (fora do filtro de tenant, permitido em Features/Platform).
        var memberships = dbContext.TenantMemberships.AsNoTracking().IgnoreQueryFilters([AppDbContext.TenantFilter]);
        var page = await tenants
            .OrderBy(t => t.Name).ThenBy(t => t.Id)
            .Select(t => new PlatformTenantResponse(
                t.Id, t.Name, t.Slug, t.IsActive, memberships.Count(m => m.TenantId == t.Id && m.IsActive), t.Version, t.CreatedAt))
            .ToPageAsync(pagination, cancellationToken);
        return Result<Page<PlatformTenantResponse>>.Success(page);
    }
}
