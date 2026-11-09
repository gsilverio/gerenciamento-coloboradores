using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace GestaoColaboradores.Api.Infrastructure.Persistence;

/// <summary>
/// Registro único dos enums de domínio como tipos ENUM nativos do PostgreSQL (snake_case),
/// compartilhado pelo host, pelo EF CLI e pelos testes.
/// </summary>
internal static class PostgresEnums
{
    internal static void Configure(NpgsqlDbContextOptionsBuilder options)
    {
        // Exemplo: options.MapEnum<EmploymentStatus>("employment_status");
        // Novos valores exigem migration via EF CLI (ALTER TYPE ... ADD VALUE).
        _ = options;
    }
}
