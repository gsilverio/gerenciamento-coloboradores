using System.Net;

namespace GestaoColaboradores.Api.IntegrationTests.Operations;

/// <summary>Frontend publicado pela própria API (imagem Docker): host isolado com um <c>wwwroot</c> temporário.</summary>
[Collection(ApiCollection.Name)]
public sealed class SpaHostingTests
{
    [Fact]
    public async Task Serves_frontend_routes_and_assets_without_hiding_api_errors()
    {
        var webRoot = Path.Combine(Path.GetTempPath(), $"gestao-colaboradores-tests-wwwroot-{Guid.CreateVersion7():N}");
        Directory.CreateDirectory(Path.Combine(webRoot, "assets"));
        await File.WriteAllTextAsync(Path.Combine(webRoot, "index.html"), "<!doctype html><title>spa-de-teste</title>");
        await File.WriteAllTextAsync(Path.Combine(webRoot, "assets", "app-abc123.js"), "console.log('ok')");
        var api = await ApiFixture.StartIsolatedAsync(new Dictionary<string, string?> { ["webroot"] = webRoot });
        try
        {
            using var client = api.CreateAnonymousClient();

            var deepLink = await client.GetAsync("/events/0195a000-0000-7000-8000-000000000000");
            var asset = await client.GetAsync("/assets/app-abc123.js");
            var unknownApi = await client.GetAsync("/api/v1/does-not-exist");
            var protectedApi = await client.GetAsync("/api/v1/roles");

            Assert.Equal(HttpStatusCode.OK, deepLink.StatusCode);
            Assert.Contains("spa-de-teste", await deepLink.Content.ReadAsStringAsync());
            Assert.Equal("text/html", deepLink.Content.Headers.ContentType?.MediaType);
            var spaPolicy = deepLink.Headers.GetValues("Content-Security-Policy").Single();
            Assert.Contains("script-src 'self'", spaPolicy);
            Assert.Contains("frame-ancestors 'none'", spaPolicy);
            Assert.Equal("no-cache", deepLink.Headers.CacheControl?.ToString());

            Assert.Equal(HttpStatusCode.OK, asset.StatusCode);
            Assert.Contains("immutable", asset.Headers.CacheControl?.ToString());

            Assert.Equal(HttpStatusCode.NotFound, unknownApi.StatusCode);
            Assert.Equal("application/problem+json", unknownApi.Content.Headers.ContentType?.MediaType);
            Assert.Equal("default-src 'none'; frame-ancestors 'none'", unknownApi.Headers.GetValues("Content-Security-Policy").Single());

            Assert.Equal(HttpStatusCode.Unauthorized, protectedApi.StatusCode);
        }
        finally
        {
            await api.DisposeAsync();
            Directory.Delete(webRoot, recursive: true);
        }
    }
}
