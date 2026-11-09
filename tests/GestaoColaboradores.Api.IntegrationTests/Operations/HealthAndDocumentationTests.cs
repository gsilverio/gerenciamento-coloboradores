using System.Net;
using System.Net.Http.Json;

namespace GestaoColaboradores.Api.IntegrationTests.Operations;

[Collection(PostgresCollection.Name)]
public sealed class HealthAndDocumentationTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Liveness_responds_healthy()
    {
        using var client = fixture.Api.CreateClient();

        var response = await client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.Equal("Healthy", body?.Status);
    }

    [Fact]
    public async Task Readiness_connects_to_postgres()
    {
        using var client = fixture.Api.CreateClient();

        var response = await client.GetAsync("/health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.Equal("Healthy", body?.Status);
    }

    [Fact]
    public async Task OpenApi_document_is_published()
    {
        using var client = fixture.Api.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Gestão de Colaboradores", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Unknown_route_returns_problem_details_with_trace_id()
    {
        using var client = fixture.Api.CreateClient();

        var response = await client.GetAsync("/api/v1/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("traceId", await response.Content.ReadAsStringAsync());
    }

    private sealed record HealthResponse(string Status);
}
