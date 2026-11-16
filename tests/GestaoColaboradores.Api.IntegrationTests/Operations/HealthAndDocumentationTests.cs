using System.Net;
using System.Net.Http.Json;

namespace GestaoColaboradores.Api.IntegrationTests.Operations;

[Collection(ApiCollection.Name)]
public sealed class HealthAndDocumentationTests(ApiFixture fixture)
{
    [Fact]
    public async Task Liveness_responds_healthy()
    {
        using var client = fixture.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", (await response.Content.ReadFromJsonAsync<HealthResponse>())?.Status);
    }

    [Fact]
    public async Task Readiness_connects_to_database()
    {
        using var client = fixture.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", (await response.Content.ReadFromJsonAsync<HealthResponse>())?.Status);
    }

    [Fact]
    public async Task OpenApi_documents_enums_as_member_names()
    {
        using var client = fixture.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");
        var document = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Gestão de Colaboradores", document);
        Assert.Contains("\"Absent\"", document);
        Assert.Contains("\"Present\"", document);
    }

    [Fact]
    public async Task Swagger_is_public_but_documented_routes_require_bearer_token()
    {
        using var client = fixture.CreateAnonymousClient();

        var swagger = await client.GetAsync("/swagger/index.html");
        var document = await client.GetAsync("/openapi/v1.json");
        var protectedRoute = await client.GetAsync("/api/v1/events");

        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);
        Assert.Equal(HttpStatusCode.OK, document.StatusCode);
        Assert.Contains("\"bearer\"", await document.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Unauthorized, protectedRoute.StatusCode);
    }

    [Fact]
    public async Task Unknown_route_returns_problem_details_with_trace_id()
    {
        using var client = fixture.CreateClient();

        var response = await client.GetAsync("/api/v1/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("traceId", await response.Content.ReadAsStringAsync());
    }

    private sealed record HealthResponse(string Status);
}
