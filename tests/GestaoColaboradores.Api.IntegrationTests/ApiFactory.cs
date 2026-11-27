using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace GestaoColaboradores.Api.IntegrationTests;

/// <summary>
/// Host da API apontando para o banco de teste; migrations são aplicadas na subida.
/// Chaves do Data Protection ficam em diretório temporário próprio, e os limites de requisição são altos
/// para não interferir nos testes funcionais (testes de segurança passam limites próprios em <paramref name="settings"/>).
/// </summary>
public sealed class ApiFactory(string connectionString, string keysPath, IReadOnlyDictionary<string, string?>? settings = null)
    : WebApplicationFactory<Program>
{
    /// <summary>Chave de provisionamento usada pelos testes.</summary>
    public const string ProvisioningKey = "chave-de-provisionamento-dos-testes-0123456789";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Persistence:ConnectionString", connectionString);
        builder.UseSetting("Authentication:KeysPath", keysPath);
        builder.UseSetting("Provisioning:Key", ProvisioningKey);
        builder.UseSetting("Security:RateLimiting:AuthPermitLimit", "100000");
        builder.UseSetting("Security:RateLimiting:PublicRegistrationPermitLimit", "100000");
        builder.UseSetting("Security:RateLimiting:GlobalPermitLimit", "100000");
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
            builder.UseSetting(key, value);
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
