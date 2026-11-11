using System.Net.Http.Headers;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;

namespace GestaoColaboradores.Api.IntegrationTests;

/// <summary>
/// API com banco SQLite em arquivo temporário (mesmo provedor de produção), compartilhado pela coleção.
/// Na subida provisiona um usuário de teste, conclui a troca da senha inicial e guarda o access token
/// usado por <see cref="CreateClient"/>. Cada teste cria os próprios dados, isolando-os.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private readonly string _databasePath = Path.Combine(Path.GetTempPath(), $"gestao-colaboradores-tests-{Guid.CreateVersion7():N}.db");
    private readonly string _keysPath = Path.Combine(Path.GetTempPath(), $"gestao-colaboradores-tests-keys-{Guid.CreateVersion7():N}");
    private readonly IReadOnlyDictionary<string, string?>? _settings;
    private readonly bool _authenticate;
    private string? _accessToken;

    /// <summary>Fixture padrão da coleção, já autenticada.</summary>
    public ApiFixture() : this(null, authenticate: true)
    {
    }

    private ApiFixture(IReadOnlyDictionary<string, string?>? settings, bool authenticate)
    {
        _settings = settings;
        _authenticate = authenticate;
    }

    /// <summary>Host da API.</summary>
    public ApiFactory Api { get; private set; } = null!;

    /// <summary>Sobe um host isolado (banco e chaves próprios) com configurações específicas, sem usuário provisionado.</summary>
    public static async Task<ApiFixture> StartIsolatedAsync(IReadOnlyDictionary<string, string?> settings)
    {
        var fixture = new ApiFixture(settings, authenticate: false);
        await fixture.InitializeAsync();
        return fixture;
    }

    /// <summary>Cliente HTTPS (necessário para o cookie <c>Secure</c>) com o access token do usuário de teste.</summary>
    public HttpClient CreateClient()
    {
        var client = CreateAnonymousClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            _accessToken ?? throw new InvalidOperationException("Fixture iniciada sem usuário autenticado."));
        return client;
    }

    /// <summary>Cliente HTTPS sem credenciais; guarda cookies entre chamadas.</summary>
    public HttpClient CreateAnonymousClient() =>
        Api.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        Api = new ApiFactory($"Data Source={_databasePath}", _keysPath, _settings);
        // Força a inicialização do host (aplica as migrations) antes dos testes.
        _ = Api.Server;
        if (!_authenticate)
            return;

        using var client = CreateAnonymousClient();
        _accessToken = await TestAuth.CreateReadyUserAsync(client);
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        await Api.DisposeAsync();
        SqliteConnection.ClearAllPools();
        foreach (var file in new[] { _databasePath, _databasePath + "-wal", _databasePath + "-shm" })
            if (File.Exists(file))
                File.Delete(file);
        if (Directory.Exists(_keysPath))
            Directory.Delete(_keysPath, recursive: true);
    }
}

/// <summary>Coleção que compartilha a mesma API e o mesmo arquivo SQLite.</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    /// <summary>Nome da coleção.</summary>
    public const string Name = "api";
}
