namespace GestaoColaboradores.Api.Infrastructure.Tenancy;

/// <summary>
/// Tenant que recebeu os dados anteriores ao multi-tenant (decisão de 16/11/2026). Semeado pela migration
/// <c>AddTenancy</c> com Id fixo; nome e slug podem ser alterados depois pela plataforma.
/// </summary>
public static class DefaultTenant
{
    /// <summary>Id fixo.</summary>
    public static readonly Guid Id = Guid.Parse("019a8f00-0000-7000-8000-000000000001");

    /// <summary>Nome inicial.</summary>
    public const string Name = "Coordenação Yuri";

    /// <summary>Slug inicial (identificador interno da empresa; os links públicos usam código opaco).</summary>
    public const string Slug = "coordenacao-yuri";

    /// <summary>Instante fixo do seed.</summary>
    public static readonly DateTimeOffset SeededAt = new(2026, 11, 16, 0, 0, 0, TimeSpan.Zero);
}
