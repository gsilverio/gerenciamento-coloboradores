using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Domain.Roles;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestaoColaboradores.Api.Infrastructure.Persistence.Seeds;

/// <summary>
/// Catálogo inicial de funções, extraído das colunas da planilha de organização do ENEM (Bloco B), do tenant padrão.
/// Tenants novos recebem uma cópia com IDs novos, feita por código na criação do tenant.
/// Exceção autorizada em 09/11/2026 à regra de "sem seed": aplicado uma única vez pela migration
/// <c>InitialCreate</c> (HasData), com IDs fixos. Funções podem ser renomeadas ou excluídas pela tela depois.
/// </summary>
internal static class StaffRoleSeed
{
    private static readonly DateTimeOffset SeededAt = new(2026, 11, 9, 0, 0, 0, TimeSpan.Zero);

    private static readonly (string Id, string Name, string? Description)[] Roles =
    [
        ("01a1c200-0000-7000-8000-000000000001", "Chefe de sala", null),
        ("01a1c200-0000-7000-8000-000000000002", "Fiscal de sala", null),
        ("01a1c200-0000-7000-8000-000000000003", "Fiscal de banheiro", null),
        ("01a1c200-0000-7000-8000-000000000004", "Volante", "Apoio sem sala fixa."),
        ("01a1c200-0000-7000-8000-000000000005", "Transcritor", "Atendimento especializado."),
        ("01a1c200-0000-7000-8000-000000000006", "Ledor", "Atendimento especializado."),
        ("01a1c200-0000-7000-8000-000000000007", "Ledor – Espanhol", "Atendimento especializado em língua estrangeira."),
        ("01a1c200-0000-7000-8000-000000000008", "Ledor – Inglês", "Atendimento especializado em língua estrangeira."),
        ("01a1c200-0000-7000-8000-000000000009", "Ledor/Transcritor", "Atendimento especializado."),
        ("01a1c200-0000-7000-8000-00000000000a", "Ledor/Transcritor – Espanhol", "Atendimento especializado em língua estrangeira."),
        ("01a1c200-0000-7000-8000-00000000000b", "Ledor/Transcritor – Inglês", "Atendimento especializado em língua estrangeira."),
    ];

    /// <summary>Nome e descrição do catálogo inicial, copiados (com IDs novos) para cada tenant criado pela plataforma.</summary>
    internal static IEnumerable<(string Name, string? Description)> Catalog => Roles.Select(role => (role.Name, role.Description));

    /// <summary>IDs fixos do catálogo inicial.</summary>
    internal static IEnumerable<Guid> Ids => Roles.Select(role => Guid.Parse(role.Id));

    /// <summary>Registra as funções iniciais no modelo (gera INSERTs na migration).</summary>
    internal static void Apply(EntityTypeBuilder<StaffRole> builder) =>
        builder.HasData(Roles.Select(role => new
        {
            Id = Guid.Parse(role.Id),
            TenantId = DefaultTenant.Id,
            role.Name,
            NormalizedName = SearchText.Normalize(role.Name),
            role.Description,
            // Versão inicial fixa: o domínio renova a versão na primeira edição.
            Version = Guid.Parse(role.Id),
            CreatedAt = SeededAt,
            UpdatedAt = SeededAt,
        }));
}
