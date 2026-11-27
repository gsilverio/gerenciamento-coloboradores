using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Infrastructure.Tenancy;

/// <summary>Tenant acessível a um usuário (vínculo e tenant ativos).</summary>
/// <param name="Id">Tenant.</param>
/// <param name="Name">Nome.</param>
/// <param name="Slug">Identificador público.</param>
/// <param name="Role">Papel do usuário nele.</param>
public sealed record AccessibleTenant(Guid Id, string Name, string Slug, TenantRole Role);

/// <summary>Tenant e papel escolhidos para uma sessão (gravados no token).</summary>
/// <param name="TenantId">Tenant ativo.</param>
/// <param name="Role">Papel do usuário nele no momento da emissão.</param>
public sealed record SessionTenant(Guid TenantId, TenantRole Role);

/// <summary>
/// Consulta de acesso de usuários a tenants: só conta vínculo ativo em tenant ativo. O administrador da plataforma
/// (decisão de 26/11/2026) acessa **qualquer tenant ativo** como <see cref="TenantRole.Owner"/>, mesmo sem vínculo, para
/// acompanhar e dar suporte às coordenações nas mesmas telas delas. Usada na emissão de tokens (login, renovação, troca de
/// tenant) e na resolução do tenant de cada requisição.
/// </summary>
public sealed class TenantAccess(AppDbContext dbContext)
{
    /// <summary>Papel do administrador da plataforma em qualquer tenant ativo.</summary>
    public const TenantRole PlatformAdminRole = TenantRole.Owner;

    /// <summary>Tenants acessíveis ao usuário, em ordem alfabética (todos os ativos, para o administrador da plataforma).</summary>
    public async Task<IReadOnlyList<AccessibleTenant>> ListAsync(Guid userId, CancellationToken cancellationToken)
    {
        if (await IsPlatformAdminAsync(userId, cancellationToken))
            return await ActiveTenants()
                .OrderBy(tenant => tenant.Name).ThenBy(tenant => tenant.Id)
                .Select(tenant => new AccessibleTenant(tenant.Id, tenant.Name, tenant.Slug, PlatformAdminRole))
                .ToListAsync(cancellationToken);

        return await Accessible(userId)
            .OrderBy(pair => pair.Tenant.Name).ThenBy(pair => pair.Tenant.Id)
            .Select(pair => new AccessibleTenant(pair.Tenant.Id, pair.Tenant.Name, pair.Tenant.Slug, pair.Membership.Role))
            .ToListAsync(cancellationToken);
    }

    /// <summary>Papel do usuário no tenant, ou <c>null</c> sem acesso (sem vínculo, vínculo ou tenant inativo).</summary>
    public async Task<TenantRole?> FindRoleAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken) =>
        await FindRoleAsync(userId, tenantId, await IsPlatformAdminAsync(userId, cancellationToken), cancellationToken);

    /// <summary>Como a outra sobrecarga, quando quem chama já sabe se o usuário administra a plataforma (sem nova consulta).</summary>
    public Task<TenantRole?> FindRoleAsync(Guid userId, Guid tenantId, bool isPlatformAdmin, CancellationToken cancellationToken) =>
        isPlatformAdmin
            ? ActiveTenants().Where(tenant => tenant.Id == tenantId).Select(_ => (TenantRole?)PlatformAdminRole).SingleOrDefaultAsync(cancellationToken)
            : Accessible(userId)
                .Where(pair => pair.Tenant.Id == tenantId)
                .Select(pair => (TenantRole?)pair.Membership.Role)
                .SingleOrDefaultAsync(cancellationToken);

    /// <summary>
    /// Tenant da nova sessão. Pedido explícito vale só se o usuário ainda tiver acesso (senão a sessão fica sem tenant,
    /// sem trocar de empresa às escondidas); sem pedido, entra direto quando há exatamente um tenant acessível.
    /// </summary>
    public async Task<SessionTenant?> ChooseForSessionAsync(Guid userId, Guid? requestedTenantId, CancellationToken cancellationToken)
    {
        if (requestedTenantId is { } requested)
            return await FindRoleAsync(userId, requested, cancellationToken) is { } role ? new SessionTenant(requested, role) : null;

        var accessible = (await ListAsync(userId, cancellationToken)).Take(2).ToList();
        return accessible.Count == 1 ? new SessionTenant(accessible[0].Id, accessible[0].Role) : null;
    }

    /// <summary>
    /// Verdadeiro se o usuário pertence só a este tenant (nenhum vínculo, nem inativo, em outro) e não é administrador
    /// da plataforma. Só nesse caso a gestão do tenant altera credenciais dele, que valem para todas as empresas.
    /// </summary>
    public async Task<bool> IsExclusiveToTenantAsync(Guid userId, Guid tenantId, CancellationToken cancellationToken)
    {
        var isPlatformAdmin = await dbContext.Users.AsNoTracking()
            .Where(user => user.Id == userId)
            .Select(user => (bool?)user.IsPlatformAdmin)
            .SingleOrDefaultAsync(cancellationToken);
        if (isPlatformAdmin is not false)
            return false;

        return !await dbContext.TenantMemberships.AsNoTracking().IgnoreQueryFilters([AppDbContext.TenantFilter])
            .AnyAsync(membership => membership.UserId == userId && membership.TenantId != tenantId, cancellationToken);
    }

    private Task<bool> IsPlatformAdminAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.Users.AsNoTracking().AnyAsync(user => user.Id == userId && user.IsPlatformAdmin && user.IsActive, cancellationToken);

    private IQueryable<Tenant> ActiveTenants() => dbContext.Tenants.AsNoTracking().Where(tenant => tenant.IsActive);

    private IQueryable<MembershipAndTenant> Accessible(Guid userId) =>
        // Vínculos de todos os tenants do usuário: única leitura fora do filtro de tenant, restrita à infraestrutura de tenancy.
        from membership in dbContext.TenantMemberships.AsNoTracking().IgnoreQueryFilters([AppDbContext.TenantFilter])
        join tenant in dbContext.Tenants.AsNoTracking() on membership.TenantId equals tenant.Id
        where membership.UserId == userId && membership.IsActive && tenant.IsActive
        select new MembershipAndTenant { Membership = membership, Tenant = tenant };

    private sealed class MembershipAndTenant
    {
        public required TenantMembership Membership { get; init; }

        public required Tenant Tenant { get; init; }
    }
}
