using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>
/// Convenção de enums no SQLite: texto com o nome do membro C# e CHECK com os membros válidos.
/// Ao migrar para PostgreSQL, substituir por ENUM nativo (ver regras de arquitetura, seção 11).
/// </summary>
internal static class EnumColumnExtensions
{
    private const int MaxLength = 50;

    internal static PropertyBuilder<TEnum> IsEnumText<TEnum>(this PropertyBuilder<TEnum> property)
        where TEnum : struct, Enum =>
        property.HasConversion<string>().HasMaxLength(MaxLength);

    internal static PropertyBuilder<TEnum?> IsEnumText<TEnum>(this PropertyBuilder<TEnum?> property)
        where TEnum : struct, Enum =>
        property.HasConversion<string?>().HasMaxLength(MaxLength);

    /// <summary>Adiciona CHECK restringindo a coluna aos nomes dos membros de <typeparamref name="TEnum"/>.</summary>
    internal static void HasEnumCheck<TEntity, TEnum>(this EntityTypeBuilder<TEntity> entity, string column, bool nullable = false)
        where TEntity : class
        where TEnum : struct, Enum
    {
        var values = string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name}'"));
        var sql = nullable
            ? $"\"{column}\" IS NULL OR \"{column}\" IN ({values})"
            : $"\"{column}\" IN ({values})";
        entity.ToTable(table => table.HasCheckConstraint($"CK_{entity.Metadata.GetTableName()}_{column}", sql));
    }
}
