using System.Data.Common;
using System.Globalization;
using GestaoColaboradores.Api.Infrastructure.Persistence.Seeds;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql;

namespace GestaoColaboradores.Api.Infrastructure.Persistence.SqliteImport;

/// <summary>
/// Migração única dos dados do banco SQLite usado até 16/11/2026 para o PostgreSQL.
/// Executada por <c>dotnet GestaoColaboradores.Api.dll import-sqlite &lt;arquivo.db&gt;</c> com o banco em <see cref="TargetMigration"/>:
/// copia tabela a tabela, preservando IDs, numa única transação, e confere as contagens antes de confirmar.
/// Só roda em banco de destino vazio (apenas o catálogo inicial de funções, que é substituído pelo do SQLite).
/// Conversões: GUID texto → <c>uuid</c>, <c>DateTimeOffset</c> binário → <c>timestamptz</c> UTC, data ISO → <c>date</c>,
/// inteiro 0/1 → <c>boolean</c>, nome do membro do enum → rótulo snake_case do ENUM nativo.
/// </summary>
internal sealed class SqliteImporter(AppDbContext dbContext, ILogger<SqliteImporter> logger)
{
    /// <summary>
    /// Migration do PostgreSQL com esquema equivalente ao último do SQLite. A cópia é feita nela; as migrations
    /// seguintes (ex.: <c>AddTenancy</c>) são aplicadas depois, convertendo os dados copiados.
    /// </summary>
    internal const string TargetMigration = "20261116200256_InitialCreate";

    /// <summary>Nome do comando na linha de comando.</summary>
    internal const string CommandName = "import-sqlite";

    // Última migration do período SQLite: a origem precisa estar nesse esquema.
    private const string LastSqliteMigration = "20261116115616_AddCollaboratorPool";

    // Ordem respeita as chaves estrangeiras (pais antes dos filhos).
    private static readonly string[] Tables =
    [
        "staff_roles", "events", "collaborators", "event_staff_members",
        "users", "user_claims", "user_logins", "user_tokens",
    ];

    private static readonly DateTimeOffsetToBinaryConverter BinaryDateTimeOffset = new();

    /// <summary>
    /// Separa o comando de importação dos argumentos do host. Retorna o caminho do arquivo SQLite
    /// (ou <c>null</c> quando a API deve subir normalmente) e os argumentos restantes.
    /// </summary>
    internal static (string? SourcePath, string[] HostArgs) ParseArgs(string[] args)
    {
        if (args.Length == 0 || args[0] != CommandName)
            return (null, args);
        if (args.Length < 2 || string.IsNullOrWhiteSpace(args[1]))
            throw new ArgumentException($"Uso: {CommandName} <caminho do arquivo .db>");
        return (Path.GetFullPath(args[1]), args[2..]);
    }

    /// <summary>Copia os dados do arquivo SQLite para o banco configurado.</summary>
    internal async Task ImportAsync(string sourcePath, CancellationToken cancellationToken)
    {
        if (!File.Exists(sourcePath))
            throw new FileNotFoundException("Arquivo SQLite não encontrado.", sourcePath);

        await using var source = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = sourcePath,
            Mode = SqliteOpenMode.ReadOnly,
            Pooling = false,
        }.ToString());
        await source.OpenAsync(cancellationToken);
        await EnsureKnownTablesAsync(source, cancellationToken);

        var target = (NpgsqlConnection)dbContext.Database.GetDbConnection();
        await target.OpenAsync(cancellationToken);
        await using var transaction = await target.BeginTransactionAsync(cancellationToken);

        await EnsureTargetIsEmptyAsync(target, transaction, cancellationToken);
        await ExecuteAsync(target, transaction, """DELETE FROM "staff_roles";""", cancellationToken);

        foreach (var table in Tables)
        {
            var copied = await CopyTableAsync(source, target, transaction, table, cancellationToken);
            var expected = await CountAsync(source, table, cancellationToken);
            var actual = await CountAsync(target, table, cancellationToken, transaction);
            if (copied != expected || actual != expected)
                throw new InvalidOperationException($"Contagem divergente em {table}: origem {expected}, copiados {copied}, destino {actual}.");
            logger.LogInformation("Tabela {Table} importada: {Rows} registros", table, expected);
        }

        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Importação do SQLite concluída");
    }

    private static async Task EnsureKnownTablesAsync(SqliteConnection source, CancellationToken cancellationToken)
    {
        await using (var history = source.CreateCommand())
        {
            history.CommandText = "SELECT COUNT(*) FROM \"__EFMigrationsHistory\" WHERE \"MigrationId\" = $id";
            history.Parameters.AddWithValue("$id", LastSqliteMigration);
            if (Convert.ToInt64(await history.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture) == 0)
                throw new InvalidOperationException(
                    $"O SQLite de origem não está na última versão do esquema ({LastSqliteMigration}). " +
                    "Suba uma vez a versão anterior da API (commit f75e790) apontando para esse arquivo e repita a importação.");
        }

        await using var command = source.CreateCommand();
        command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' AND name NOT IN ('__EFMigrationsHistory', '__EFMigrationsLock')";
        var unknown = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            if (!Tables.Contains(reader.GetString(0)))
                unknown.Add(reader.GetString(0));
        if (unknown.Count > 0)
            throw new InvalidOperationException($"Tabelas do SQLite sem destino na importação: {string.Join(", ", unknown)}.");
    }

    private static async Task EnsureTargetIsEmptyAsync(NpgsqlConnection target, NpgsqlTransaction transaction, CancellationToken cancellationToken)
    {
        foreach (var table in Tables.Where(table => table != "staff_roles"))
            if (await CountAsync(target, table, cancellationToken, transaction) > 0)
                throw new InvalidOperationException($"O banco de destino já tem dados em {table}; a importação só roda em banco novo.");

        await using var command = new NpgsqlCommand("""SELECT COUNT(*) FROM "staff_roles" WHERE NOT ("Id" = ANY(@seed))""", target, transaction);
        command.Parameters.AddWithValue("seed", StaffRoleSeed.Ids.ToArray());
        if ((long)(await command.ExecuteScalarAsync(cancellationToken))! > 0)
            throw new InvalidOperationException("O banco de destino já tem funções cadastradas além do catálogo inicial; a importação só roda em banco novo.");
    }

    private static async Task<int> CopyTableAsync(
        SqliteConnection source, NpgsqlConnection target, NpgsqlTransaction transaction, string table, CancellationToken cancellationToken)
    {
        var targetColumns = await GetTargetColumnsAsync(target, transaction, table, cancellationToken);
        var sourceColumns = await GetSourceColumnsAsync(source, table, cancellationToken);
        var missingInTarget = sourceColumns.Except(targetColumns.Keys).ToList();
        var missingInSource = targetColumns.Keys.Except(sourceColumns).ToList();
        if (missingInTarget.Count > 0 || missingInSource.Count > 0)
            throw new InvalidOperationException(
                $"Esquema divergente em {table}: só no SQLite [{string.Join(", ", missingInTarget)}], só no PostgreSQL [{string.Join(", ", missingInSource)}].");

        var columns = sourceColumns;
        var columnList = string.Join(", ", columns.Select(column => $"\"{column}\""));
        var parameterList = string.Join(", ", columns.Select((_, index) => $"@p{index}"));
        var insertSql = $"""INSERT INTO "{table}" ({columnList}) VALUES ({parameterList})""";

        await using var select = source.CreateCommand();
        select.CommandText = $"""SELECT {columnList} FROM "{table}" """;
        await using var reader = await select.ExecuteReaderAsync(cancellationToken);
        var copied = 0;
        while (await reader.ReadAsync(cancellationToken))
        {
            await using var insert = new NpgsqlCommand(insertSql, target, transaction);
            for (var index = 0; index < columns.Count; index++)
                insert.Parameters.Add(ToParameter($"p{index}", reader.GetValue(index), targetColumns[columns[index]], table, columns[index]));
            await insert.ExecuteNonQueryAsync(cancellationToken);
            copied++;
        }

        foreach (var (column, _) in targetColumns.Where(pair => pair.Value.IsIdentity))
            await ExecuteAsync(target, transaction,
                $"""SELECT setval(pg_get_serial_sequence('"{table}"', '{column}'), COALESCE(MAX("{column}"), 0) + 1, false) FROM "{table}";""",
                cancellationToken);
        return copied;
    }

    private static NpgsqlParameter ToParameter(string name, object value, TargetColumn column, string table, string columnName)
    {
        var parameter = new NpgsqlParameter { ParameterName = name };
        if (value is DBNull)
        {
            parameter.Value = DBNull.Value;
            if (column.DataType == "USER-DEFINED")
                parameter.DataTypeName = column.UdtName;
            return parameter;
        }

        switch (column.DataType)
        {
            case "uuid":
                parameter.Value = value is byte[] bytes ? new Guid(bytes) : Guid.Parse(Convert.ToString(value, CultureInfo.InvariantCulture)!);
                break;
            case "timestamp with time zone":
                parameter.Value = value is long binary
                    ? ((DateTimeOffset)BinaryDateTimeOffset.ConvertFromProvider(binary)!).ToUniversalTime()
                    : DateTimeOffset.Parse(Convert.ToString(value, CultureInfo.InvariantCulture)!, CultureInfo.InvariantCulture).ToUniversalTime();
                break;
            case "date":
                parameter.Value = DateOnly.ParseExact(Convert.ToString(value, CultureInfo.InvariantCulture)!, "yyyy-MM-dd", CultureInfo.InvariantCulture);
                break;
            case "boolean":
                parameter.Value = Convert.ToInt64(value, CultureInfo.InvariantCulture) != 0;
                break;
            case "integer":
                parameter.Value = Convert.ToInt32(value, CultureInfo.InvariantCulture);
                break;
            case "bigint":
                parameter.Value = Convert.ToInt64(value, CultureInfo.InvariantCulture);
                break;
            case "character" or "character varying" or "text":
                parameter.Value = Convert.ToString(value, CultureInfo.InvariantCulture)!;
                break;
            case "USER-DEFINED":
                parameter.Value = PostgresEnums.ToLabel(Convert.ToString(value, CultureInfo.InvariantCulture)!);
                parameter.DataTypeName = column.UdtName;
                break;
            default:
                throw new InvalidOperationException($"Tipo {column.DataType} sem conversão definida ({table}.{columnName}).");
        }

        return parameter;
    }

    private static async Task<Dictionary<string, TargetColumn>> GetTargetColumnsAsync(
        NpgsqlConnection target, NpgsqlTransaction transaction, string table, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(
            "SELECT column_name, data_type, udt_name, is_identity FROM information_schema.columns WHERE table_schema = current_schema() AND table_name = @table",
            target, transaction);
        command.Parameters.AddWithValue("table", table);
        var columns = new Dictionary<string, TargetColumn>(StringComparer.Ordinal);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            columns[reader.GetString(0)] = new TargetColumn(reader.GetString(1), reader.GetString(2), reader.GetString(3) == "YES");
        if (columns.Count == 0)
            throw new InvalidOperationException($"Tabela {table} não existe no PostgreSQL; aplique as migrations antes.");
        return columns;
    }

    private static async Task<List<string>> GetSourceColumnsAsync(SqliteConnection source, string table, CancellationToken cancellationToken)
    {
        await using var command = source.CreateCommand();
        command.CommandText = $"""PRAGMA table_info("{table}")""";
        var columns = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            columns.Add(reader.GetString(1));
        if (columns.Count == 0)
            throw new InvalidOperationException($"Tabela {table} não existe no SQLite de origem.");
        return columns;
    }

    private static async Task<long> CountAsync(DbConnection connection, string table, CancellationToken cancellationToken, DbTransaction? transaction = null)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"""SELECT COUNT(*) FROM "{table}" """;
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);
    }

    private static async Task ExecuteAsync(NpgsqlConnection target, NpgsqlTransaction transaction, string sql, CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, target, transaction);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private sealed record TargetColumn(string DataType, string UdtName, bool IsIdentity);
}
