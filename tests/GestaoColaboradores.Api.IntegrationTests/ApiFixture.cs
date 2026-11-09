using Microsoft.Data.Sqlite;

namespace GestaoColaboradores.Api.IntegrationTests;

/// <summary>
/// API com banco SQLite em arquivo temporário (mesmo provedor de produção), compartilhado pela coleção.
/// Cada teste cria o próprio evento, isolando seus dados.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"gestao-colaboradores-tests-{Guid.CreateVersion7():N}.db");

    /// <summary>Host da API.</summary>
    public ApiFactory Api { get; private set; } = null!;

    /// <inheritdoc />
    public Task InitializeAsync()
    {
        Api = new ApiFactory($"Data Source={_databasePath}");
        // Força a inicialização do host (aplica as migrations) antes dos testes.
        _ = Api.Server;
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        await Api.DisposeAsync();
        SqliteConnection.ClearAllPools();
        foreach (var file in new[] { _databasePath, _databasePath + "-wal", _databasePath + "-shm" })
            if (File.Exists(file))
                File.Delete(file);
    }
}

/// <summary>Coleção que compartilha a mesma API e o mesmo arquivo SQLite.</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    /// <summary>Nome da coleção.</summary>
    public const string Name = "api";
}
