using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GestaoColaboradores.Api.IntegrationTests;

/// <summary>Host da API apontando para o PostgreSQL descartável do Testcontainers; migrations são aplicadas na subida.</summary>
public sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Persistence:ConnectionString", connectionString);
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["Persistence:ConnectionString"] = connectionString }));
        builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(new FixedTimeProvider()));
    }
}

/// <summary>Relógio fixo para testes determinísticos.</summary>
public sealed class FixedTimeProvider(DateTimeOffset? now = null) : TimeProvider
{
    private readonly DateTimeOffset _now = now ?? new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow() => _now;
}
