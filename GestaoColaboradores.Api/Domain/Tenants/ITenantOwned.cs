namespace GestaoColaboradores.Api.Domain.Tenants;

/// <summary>
/// Entidade que pertence a um único tenant. A infraestrutura aplica o filtro global por tenant a toda entidade
/// que implementa esta interface e recusa gravá-la com tenant diferente do ativo.
/// O tenant é definido na criação (factory) e nunca muda.
/// </summary>
public interface ITenantOwned
{
    /// <summary>Tenant dono do registro.</summary>
    Guid TenantId { get; }
}
