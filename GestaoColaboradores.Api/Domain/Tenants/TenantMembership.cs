namespace GestaoColaboradores.Api.Domain.Tenants;

/// <summary>Papel de um usuário dentro de um tenant.</summary>
public enum TenantRole
{
    /// <summary>Opera eventos, colaboradores e funções.</summary>
    Member,

    /// <summary>Também gerencia os usuários do tenant.</summary>
    Admin,

    /// <summary>Também gerencia administradores e os dados do tenant.</summary>
    Owner,
}

/// <summary>
/// Vínculo de um usuário (global) com um tenant, com o papel dele ali. O usuário só acessa os tenants em que
/// tem vínculo ativo. É <see cref="ITenantOwned"/>: a gestão de membros enxerga só o tenant ativo; a consulta de todos
/// os vínculos de um usuário (login, troca de tenant) fica restrita à infraestrutura de tenancy.
/// </summary>
public sealed class TenantMembership : ITenantOwned
{
    private TenantMembership()
    {
    }

    /// <summary>Identificador (UUID v7).</summary>
    public Guid Id { get; private set; }

    /// <inheritdoc />
    public Guid TenantId { get; private set; }

    /// <summary>Usuário (identidade da infraestrutura).</summary>
    public Guid UserId { get; private set; }

    /// <summary>Papel no tenant.</summary>
    public TenantRole Role { get; private set; }

    /// <summary>Vínculo inativo não dá acesso ao tenant.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Token de concorrência renovado a cada alteração.</summary>
    public Guid Version { get; private set; }

    /// <summary>Instante de criação (UTC).</summary>
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Instante da última alteração (UTC).</summary>
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Cria um vínculo ativo. A unicidade (tenant, usuário) é verificada pelo handler.</summary>
    public static TenantMembership Create(Guid tenantId, Guid userId, TenantRole role, DateTimeOffset now)
    {
        if (tenantId == Guid.Empty)
            throw new ArgumentException("Tenant obrigatório.", nameof(tenantId));
        if (userId == Guid.Empty)
            throw new ArgumentException("Usuário obrigatório.", nameof(userId));

        return new TenantMembership
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            UserId = userId,
            Role = role,
            IsActive = true,
            Version = Guid.CreateVersion7(),
            CreatedAt = now,
            UpdatedAt = now,
        };
    }

    /// <summary>Retira o acesso ao tenant (efeito na requisição seguinte). A regra do último Owner fica no handler.</summary>
    public void Deactivate(DateTimeOffset now) => Change(Role, isActive: false, now);

    /// <summary>
    /// Define papel e situação do vínculo; efeito na requisição seguinte, pois o papel é conferido no banco a cada uma.
    /// Sem diferença nada muda (nem a versão). Quem pode alterar e a regra do último Owner ficam no handler, que
    /// enxerga os demais vínculos do tenant.
    /// </summary>
    /// <returns>Verdadeiro se algo mudou.</returns>
    public bool Change(TenantRole role, bool isActive, DateTimeOffset now)
    {
        if (role == Role && isActive == IsActive)
            return false;

        Role = role;
        IsActive = isActive;
        Version = Guid.CreateVersion7();
        UpdatedAt = now;
        return true;
    }

    /// <summary>Vínculo que conta como Owner ativo (a empresa precisa de pelo menos um).</summary>
    public bool IsActiveOwner => IsActive && Role is TenantRole.Owner;
}
