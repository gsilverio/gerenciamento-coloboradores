using GestaoColaboradores.Api.Domain.Tenants;

namespace GestaoColaboradores.Api.Infrastructure.Tenancy;

/// <summary>
/// Tenant da requisição atual. Lido pelo filtro global do <c>AppDbContext</c>, pelas políticas de autorização e pelos
/// handlers que criam dados do tenant; nunca vem de query, rota ou corpo. Sem tenant definido, consultas a dados de
/// tenant não devolvem nada.
/// </summary>
public interface ITenantContext
{
    /// <summary>Tenant ativo, ou <c>null</c> quando a requisição não tem tenant.</summary>
    Guid? TenantId { get; }

    /// <summary>Papel do usuário no tenant ativo (conferido no banco nesta requisição).</summary>
    TenantRole? Role { get; }

    /// <summary>Usuário autenticado é administrador da plataforma (conferido no banco nesta requisição).</summary>
    bool IsPlatformAdmin { get; }

    /// <summary>Tenant ativo; lança exceção (bug) quando a rota exigia tenant e ele não foi definido.</summary>
    Guid RequireTenantId();

    /// <summary>Indica se a requisição pode gravar dados de <paramref name="tenantId"/> (o ativo ou o liberado pela plataforma).</summary>
    bool CanWrite(Guid tenantId);
}

/// <summary>Implementação scoped de <see cref="ITenantContext"/>, definida uma única vez por requisição.</summary>
public sealed class TenantContext : ITenantContext
{
    private bool _isSet;
    private Guid? _platformWriteTenantId;

    /// <inheritdoc />
    public Guid? TenantId { get; private set; }

    /// <inheritdoc />
    public TenantRole? Role { get; private set; }

    /// <inheritdoc />
    public bool IsPlatformAdmin { get; private set; }

    /// <inheritdoc />
    public Guid RequireTenantId() =>
        TenantId ?? throw new InvalidOperationException("Tenant não definido para esta requisição.");

    /// <inheritdoc />
    public bool CanWrite(Guid tenantId) => tenantId == TenantId || tenantId == _platformWriteTenantId;

    /// <summary>
    /// Libera, enquanto o retorno não for descartado, a gravação de dados de <paramref name="tenantId"/> por um administrador
    /// da plataforma sem vínculo nele (ex.: catálogo e primeiro Owner de uma empresa nova). Uso restrito a <c>Features/Platform/</c>.
    /// </summary>
    public IDisposable AllowPlatformWrites(Guid tenantId)
    {
        if (!IsPlatformAdmin)
            throw new InvalidOperationException("Somente o administrador da plataforma grava dados de outro tenant.");
        if (_platformWriteTenantId is not null)
            throw new InvalidOperationException("Já há uma liberação de gravação ativa.");
        _platformWriteTenantId = tenantId;
        return new Release(this);
    }

    /// <summary>Define o contexto da requisição. Uma segunda definição indica bug e lança exceção.</summary>
    public void Set(Guid? tenantId, TenantRole? role, bool isPlatformAdmin = false)
    {
        if (_isSet)
            throw new InvalidOperationException("O tenant da requisição já foi definido.");
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant inválido.", nameof(tenantId));
        TenantId = tenantId;
        Role = tenantId is null ? null : role;
        IsPlatformAdmin = isPlatformAdmin;
        _isSet = true;
    }

    private sealed class Release(TenantContext owner) : IDisposable
    {
        public void Dispose() => owner._platformWriteTenantId = null;
    }
}
