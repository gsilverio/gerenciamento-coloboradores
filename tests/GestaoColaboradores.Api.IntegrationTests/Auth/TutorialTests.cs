using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Domain.Tutorials;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.IntegrationTests.Auth;

/// <summary>Tutoriais vistos: gravados por usuário, sem repetição e sem afetar os demais usuários.</summary>
[Collection(ApiCollection.Name)]
public sealed class TutorialTests(ApiFixture fixture)
{
    [Fact]
    public async Task Completed_tutorial_is_persisted_once_and_only_for_its_user()
    {
        using var client = fixture.CreateAnonymousClient();
        using var otherClient = fixture.CreateAnonymousClient();
        var token = await fixture.CreateReadyUserAsync(client);
        var otherToken = await fixture.CreateReadyUserAsync(otherClient);
        var before = await MeAsync(client, token);

        var first = await CompleteAsync(client, token, "EventDetails");
        var repeated = await CompleteAsync(client, token, "EventDetails");
        var after = await MeAsync(client, token);
        var other = await MeAsync(otherClient, otherToken);

        Assert.Empty(before.GetProperty("completedTutorials").EnumerateArray());
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, repeated.StatusCode);
        Assert.Equal("EventDetails", Assert.Single(after.GetProperty("completedTutorials").EnumerateArray()).GetString());
        Assert.Empty(other.GetProperty("completedTutorials").EnumerateArray());
        var userId = after.Id();
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
        {
            var stored = await dbContext.UserTutorials.AsNoTracking().SingleAsync(seen => seen.UserId == userId);
            Assert.Equal(Tutorial.EventDetails, stored.Tutorial);
        });
    }

    [Fact]
    public async Task Event_rooms_tutorial_is_stored_apart_from_the_event_one()
    {
        using var client = fixture.CreateAnonymousClient();
        var token = await fixture.CreateReadyUserAsync(client);

        var response = await CompleteAsync(client, token, "EventRooms");
        var after = await MeAsync(client, token);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("EventRooms", Assert.Single(after.GetProperty("completedTutorials").EnumerateArray()).GetString());
        var userId = after.Id();
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
            Assert.Equal(Tutorial.EventRooms, (await dbContext.UserTutorials.AsNoTracking().SingleAsync(seen => seen.UserId == userId)).Tutorial));
    }

    [Theory]
    [InlineData("Unknown")]
    [InlineData("999")]
    public async Task Unknown_tutorial_is_refused_and_not_stored(string tutorial)
    {
        using var client = fixture.CreateAnonymousClient();
        var token = await fixture.CreateReadyUserAsync(client);

        var response = await CompleteAsync(client, token, tutorial);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty((await MeAsync(client, token)).GetProperty("completedTutorials").EnumerateArray());
    }

    [Fact]
    public async Task Anonymous_request_is_refused()
    {
        using var client = fixture.CreateAnonymousClient();

        var response = await client.PutAsync("/api/v1/auth/me/tutorials/Events", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static Task<HttpResponseMessage> CompleteAsync(HttpClient client, string token, string tutorial) =>
        SendAsync(client, HttpMethod.Put, $"/api/v1/auth/me/tutorials/{tutorial}", token);

    private static async Task<JsonElement> MeAsync(HttpClient client, string token) =>
        await (await SendAsync(client, HttpMethod.Get, "/api/v1/auth/me", token)).Content.ReadFromJsonAsync<JsonElement>();

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string token)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client.SendAsync(request);
    }
}
