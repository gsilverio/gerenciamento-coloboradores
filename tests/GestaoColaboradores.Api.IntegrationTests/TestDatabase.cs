using Npgsql;
using Testcontainers.PostgreSql;

namespace GestaoColaboradores.Api.IntegrationTests;

/// <summary>
/// PostgreSQL de teste (mesmo provedor de produção) em contêiner único por execução, via Testcontainers.
/// Cada fixture recebe um banco próprio, criado vazio e removido no descarte; o contêiner é encerrado pelo
/// Testcontainers ao fim do processo.
/// </summary>
internal static class TestDatabase
{
    private static readonly SemaphoreSlim StartLock = new(1, 1);
    private static PostgreSqlContainer? _container;

    /// <summary>Cria um banco vazio e devolve a connection string dele.</summary>
    public static async Task<string> CreateAsync()
    {
        var container = await GetContainerAsync();
        var name = $"test_{Guid.CreateVersion7():N}";
        await using (var connection = new NpgsqlConnection(container.GetConnectionString()))
        {
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand($"CREATE DATABASE \"{name}\"", connection);
            await command.ExecuteNonQueryAsync();
        }

        return new NpgsqlConnectionStringBuilder(container.GetConnectionString()) { Database = name }.ToString();
    }

    /// <summary>Remove o banco criado por <see cref="CreateAsync"/>, encerrando conexões abertas.</summary>
    public static async Task DropAsync(string connectionString)
    {
        if (_container is null)
            return;
        NpgsqlConnection.ClearAllPools();
        var name = new NpgsqlConnectionStringBuilder(connectionString).Database;
        await using var connection = new NpgsqlConnection(_container.GetConnectionString());
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<PostgreSqlContainer> GetContainerAsync()
    {
        if (_container is not null)
            return _container;
        await StartLock.WaitAsync();
        try
        {
            if (_container is null)
            {
                var container = new PostgreSqlBuilder("postgres:17-alpine").Build();
                await container.StartAsync();
                _container = container;
            }

            return _container;
        }
        finally
        {
            StartLock.Release();
        }
    }
}
