using Testcontainers.PostgreSql;

namespace GestaoColaboradores.Api.IntegrationTests;

/// <summary>PostgreSQL real e descartável compartilhado pela coleção de testes, com a API já iniciada.</summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17.0").Build();

    /// <summary>Host da API ligado ao contêiner.</summary>
    public ApiFactory Api { get; private set; } = null!;

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        Api = new ApiFactory(_container.GetConnectionString());
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        await Api.DisposeAsync();
        await _container.DisposeAsync();
    }
}

/// <summary>Coleção que compartilha um único contêiner PostgreSQL.</summary>
[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    /// <summary>Nome da coleção.</summary>
    public const string Name = "postgres";
}
