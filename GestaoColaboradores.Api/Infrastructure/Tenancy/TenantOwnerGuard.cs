using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Infrastructure.Tenancy;

/// <summary>
/// Regra do último Owner: a empresa sempre mantém pelo menos um Owner ativo (vínculo ativo de usuário ativo).
/// Alterações concorrentes (dois Owners rebaixando um ao outro) são serializadas travando a linha do tenant até o fim
/// da transação de quem chama; a contagem roda depois da trava e enxerga o que a outra transação já gravou.
/// Conta os vínculos fora do filtro de tenant (a plataforma não tem tenant ativo), sempre restrita ao tenant informado.
/// </summary>
public sealed class TenantOwnerGuard(AppDbContext dbContext)
{
    /// <summary>Mensagem da recusa (409).</summary>
    public const string LastOwner = "A empresa precisa de pelo menos um responsável ativo. Inclua ou promova outro responsável antes.";

    /// <summary>
    /// Verdadeiro se, fora <paramref name="exceptMembershipId"/>, o tenant ainda tem Owner ativo. Exige transação aberta
    /// (a trava dura até o commit).
    /// </summary>
    public async Task<bool> HasAnotherActiveOwnerAsync(Guid tenantId, Guid exceptMembershipId, CancellationToken cancellationToken)
    {
        await LockTenantAsync(tenantId, cancellationToken);
        return await ActiveOwners(tenantId).AnyAsync(membership => membership.Id != exceptMembershipId, cancellationToken);
    }

    /// <summary>
    /// Empresas ativas em que o usuário é o único Owner ativo: desativá-lo globalmente as deixaria sem responsável.
    /// Exige transação aberta; trava cada empresa em que ele é Owner.
    /// </summary>
    public async Task<IReadOnlyList<string>> TenantsLosingLastOwnerAsync(Guid userId, CancellationToken cancellationToken)
    {
        var owned = await (
                from membership in Memberships()
                join tenant in dbContext.Tenants.AsNoTracking() on membership.TenantId equals tenant.Id
                where membership.UserId == userId && membership.IsActive && membership.Role == TenantRole.Owner && tenant.IsActive
                orderby tenant.Name
                select new { tenant.Id, tenant.Name })
            .ToListAsync(cancellationToken);

        var losing = new List<string>();
        foreach (var tenant in owned)
        {
            await LockTenantAsync(tenant.Id, cancellationToken);
            if (!await ActiveOwners(tenant.Id).AnyAsync(membership => membership.UserId != userId, cancellationToken))
                losing.Add(tenant.Name);
        }

        return losing;
    }

    private async Task LockTenantAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        if (dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException("A regra do último Owner exige transação aberta.");
        await dbContext.Database.ExecuteSqlAsync($"""SELECT 1 FROM "tenants" WHERE "Id" = {tenantId} FOR UPDATE""", cancellationToken);
    }

    private IQueryable<TenantMembership> Memberships() =>
        dbContext.TenantMemberships.AsNoTracking().IgnoreQueryFilters([AppDbContext.TenantFilter]);

    private IQueryable<TenantMembership> ActiveOwners(Guid tenantId) =>
        from membership in Memberships()
        join user in dbContext.Users.AsNoTracking() on membership.UserId equals user.Id
        where membership.TenantId == tenantId && membership.IsActive && membership.Role == TenantRole.Owner && user.IsActive
        select membership;
}
