using System.Net;

namespace GestaoColaboradores.Api.IntegrationTests.Auth;

/// <summary>
/// Cenários que exigem configuração própria do host (banco e chaves isolados). Ficam na mesma coleção para
/// não subir hosts em paralelo (o logger de inicialização do Serilog é global ao processo).
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class IsolatedSecurityTests
{
    [Fact]
    public async Task Login_attempts_above_limit_return_429_with_retry_after()
    {
        var api = await ApiFixture.StartIsolatedAsync(new Dictionary<string, string?> { ["Security:RateLimiting:AuthPermitLimit"] = "3" });
        try
        {
            using var client = api.CreateAnonymousClient();
            var statuses = new List<HttpStatusCode>();
            for (var attempt = 0; attempt < 4; attempt++)
                statuses.Add((await TestAuth.LoginAsync(client, TestAuth.NewEmail(), "qualquer senha longa")).StatusCode);
            var rejected = await TestAuth.LoginAsync(client, TestAuth.NewEmail(), "qualquer senha longa");

            Assert.Equal([HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.Unauthorized, HttpStatusCode.TooManyRequests], statuses);
            Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
            Assert.True(rejected.Headers.Contains("Retry-After"));
            Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        }
        finally
        {
            await api.DisposeAsync();
        }
    }

    [Fact]
    public async Task Provisioning_without_configured_key_does_not_exist()
    {
        var api = await ApiFixture.StartIsolatedAsync(new Dictionary<string, string?> { ["Provisioning:Key"] = "" });
        try
        {
            using var client = api.CreateAnonymousClient();

            var response = await TestAuth.ProvisionAsync(client, TestAuth.NewEmail());

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        finally
        {
            await api.DisposeAsync();
        }
    }

    [Fact]
    public async Task Api_documentation_is_off_unless_enabled()
    {
        var api = await ApiFixture.StartIsolatedAsync(new Dictionary<string, string?> { ["ApiDocumentation:Enabled"] = "false" });
        try
        {
            using var client = api.CreateAnonymousClient();

            Assert.NotEqual(HttpStatusCode.OK, (await client.GetAsync("/openapi/v1.json")).StatusCode);
            Assert.NotEqual(HttpStatusCode.OK, (await client.GetAsync("/swagger/index.html")).StatusCode);
        }
        finally
        {
            await api.DisposeAsync();
        }
    }
}
