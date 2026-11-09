using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GestaoColaboradores.Api.IntegrationTests.Events;

[Collection(ApiCollection.Name)]
public sealed class EventsTests(ApiFixture fixture)
{
    [Fact]
    public async Task Create_returns_201_with_location_and_empty_totals()
    {
        using var client = fixture.Api.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/events", new { name = "  ENEM   2026 ", date = "2026-11-08", location = "UNIFANAP" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"/api/v1/events/{created.Id()}", response.Headers.Location?.ToString());
        Assert.Equal("ENEM 2026", created.GetProperty("name").GetString());

        var fetched = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{created.Id()}");
        Assert.Equal("2026-11-08", fetched.GetProperty("date").GetString());
        Assert.Equal(0, fetched.GetProperty("staffCount").GetInt32());
        Assert.Equal(0, fetched.GetProperty("roomCount").GetInt32());
    }

    [Fact]
    public async Task Create_without_name_returns_problem_400()
    {
        using var client = fixture.Api.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/events", new { name = " ", date = "2026-11-08" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Informe o nome do evento.", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task List_is_paginated_and_searches_without_accents()
    {
        using var client = fixture.Api.CreateClient();
        var marker = Guid.CreateVersion7().ToString("N")[..8];
        await TestData.CreateEventAsync(client, $"Aplicação {marker} A");
        await TestData.CreateEventAsync(client, $"Aplicação {marker} B");
        await TestData.CreateEventAsync(client, $"Aplicação {marker} C");

        var page = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events?search=aplicacao%20{marker}&page=2&pageSize=2");

        Assert.Equal(2, page.GetProperty("page").GetInt32());
        Assert.Equal(2, page.GetProperty("pageSize").GetInt32());
        Assert.Equal(3, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, page.GetProperty("totalPages").GetInt32());
        Assert.True(page.GetProperty("hasPreviousPage").GetBoolean());
        Assert.False(page.GetProperty("hasNextPage").GetBoolean());
        Assert.Single(page.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Update_with_stale_version_returns_409_and_keeps_data()
    {
        using var client = fixture.Api.CreateClient();
        var created = await TestData.CreateEventAsync(client, "Evento original");
        var id = created.Id();
        var version = created.GetProperty("version").GetGuid();

        var first = await client.PutAsJsonAsync($"/api/v1/events/{id}", new { name = "Evento alterado", date = "2026-11-09", location = (string?)null, expectedVersion = version });
        var stale = await client.PutAsJsonAsync($"/api/v1/events/{id}", new { name = "Outra alteração", date = "2026-11-10", location = (string?)null, expectedVersion = version });

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var fetched = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{id}");
        Assert.Equal("Evento alterado", fetched.GetProperty("name").GetString());
        Assert.Equal("2026-11-09", fetched.GetProperty("date").GetString());
    }

    [Fact]
    public async Task Delete_is_blocked_while_event_has_staff()
    {
        using var client = fixture.Api.CreateClient();
        var withStaff = (await TestData.CreateEventAsync(client)).Id();
        await TestData.AddStaffAsync(client, withStaff, new { fullName = "Pessoa Fictícia", cpf = TestData.NewCpf(), roleId = (await TestData.CreateRoleAsync(client)).Id() });
        var empty = (await TestData.CreateEventAsync(client)).Id();

        var blocked = await client.DeleteAsync($"/api/v1/events/{withStaff}");
        var deleted = await client.DeleteAsync($"/api/v1/events/{empty}");

        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/events/{empty}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync($"/api/v1/events/{withStaff}")).StatusCode);
    }
}
