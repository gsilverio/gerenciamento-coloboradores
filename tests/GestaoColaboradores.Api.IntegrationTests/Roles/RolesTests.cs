using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace GestaoColaboradores.Api.IntegrationTests.Roles;

[Collection(ApiCollection.Name)]
public sealed class RolesTests(ApiFixture fixture)
{
    [Fact]
    public async Task Create_returns_201_and_role_appears_in_search()
    {
        using var client = fixture.Api.CreateClient();
        var name = TestData.Unique("Ledor – Inglês");

        var response = await client.PostAsJsonAsync("/api/v1/roles", new { name, description = "Com certificado" });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal($"/api/v1/roles/{created.Id()}", response.Headers.Location?.ToString());
        Assert.Equal("Com certificado", created.GetProperty("description").GetString());

        var page = await client.GetFromJsonAsync<JsonElement>($"/api/v1/roles?search={Uri.EscapeDataString(name.Replace("ê", "e").ToUpperInvariant())}");
        Assert.Equal(1, page.GetProperty("totalCount").GetInt32());
        Assert.Equal(0, page.GetProperty("items")[0].GetProperty("staffCount").GetInt32());
    }

    [Fact]
    public async Task Initial_catalog_from_spreadsheet_is_seeded_by_migration()
    {
        using var client = fixture.Api.CreateClient();

        var page = await client.GetFromJsonAsync<JsonElement>("/api/v1/roles?pageSize=100");
        var names = page.GetProperty("items").EnumerateArray().Select(r => r.GetProperty("name").GetString()).ToHashSet();

        string[] expected =
        [
            "Chefe de sala", "Fiscal de sala", "Fiscal de banheiro", "Volante", "Transcritor", "Ledor",
            "Ledor – Espanhol", "Ledor – Inglês", "Ledor/Transcritor", "Ledor/Transcritor – Espanhol", "Ledor/Transcritor – Inglês",
        ];
        Assert.All(expected, name => Assert.Contains(name, names));

        // Função semeada é editável como qualquer outra (versão inicial fixa aceita como expectedVersion).
        var seeded = page.GetProperty("items").EnumerateArray().First(r => r.GetProperty("name").GetString() == "Volante");
        var update = await client.PutAsJsonAsync($"/api/v1/roles/{seeded.Id()}",
            new { name = "Volante", description = "Apoio sem sala fixa.", expectedVersion = seeded.GetProperty("version").GetGuid() });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);
    }

    [Fact]
    public async Task Duplicate_name_ignoring_accents_and_case_returns_409()
    {
        using var client = fixture.Api.CreateClient();
        var name = TestData.Unique("Fiscal de Banheiro");
        await client.PostAsJsonAsync("/api/v1/roles", new { name });

        var duplicate = await client.PostAsJsonAsync("/api/v1/roles", new { name = "  " + name.ToLowerInvariant() + " " });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Empty_name_returns_400()
    {
        using var client = fixture.Api.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/roles", new { name = " " });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Rename_is_reflected_in_staff_and_stale_version_returns_409()
    {
        using var client = fixture.Api.CreateClient();
        var role = await TestData.CreateRoleAsync(client, "Volante");
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Fictícia", cpf = TestData.NewCpf(), roleId = role.Id() });
        var newName = TestData.Unique("Apoio volante");

        var renamed = await client.PutAsJsonAsync($"/api/v1/roles/{role.Id()}", new { name = newName, description = (string?)null, expectedVersion = role.GetProperty("version").GetGuid() });
        var stale = await client.PutAsJsonAsync($"/api/v1/roles/{role.Id()}", new { name = "Outro", description = (string?)null, expectedVersion = role.GetProperty("version").GetGuid() });

        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        Assert.Equal(1, (await renamed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("staffCount").GetInt32());
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var staff = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff");
        Assert.Equal(newName, staff.GetProperty("items")[0].GetProperty("roleName").GetString());
    }

    [Fact]
    public async Task Role_in_use_cannot_be_deleted()
    {
        using var client = fixture.Api.CreateClient();
        var used = await TestData.CreateRoleAsync(client, "Chefe de sala");
        var unused = await TestData.CreateRoleAsync(client, "Transcritor");
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Fictícia", cpf = TestData.NewCpf(), roleId = used.Id() });

        var blocked = await client.DeleteAsync($"/api/v1/roles/{used.Id()}");
        var deleted = await client.DeleteAsync($"/api/v1/roles/{unused.Id()}");

        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }
}
