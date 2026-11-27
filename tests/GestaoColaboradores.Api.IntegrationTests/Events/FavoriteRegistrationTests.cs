using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.IntegrationTests.Events;

/// <summary>Favoritos da base, três funções de interesse e alocação automática pelo link do evento.</summary>
[Collection(ApiCollection.Name)]
public sealed class FavoriteRegistrationTests(ApiFixture fixture)
{
    [Fact]
    public async Task Favorite_takes_the_first_open_vacancy_following_the_preference_order()
    {
        using var client = fixture.CreateClient();
        var (first, second, third) = await RolesAsync(client);
        var evt = await NewEventAsync(client);
        // 1ª opção: uma vaga na sala 101; 2ª: uma vaga na 102; 3ª: uma vaga sem sala.
        await AddRoomAsync(client, evt.Id, "102", (second, 1), (await NewRoleAsync(client), 1));
        await AddRoomAsync(client, evt.Id, "101", (first, 1), (await NewRoleAsync(client), 1));
        await SetPositionsAsync(client, evt.Id, (third, 1));

        var results = new List<JsonElement>();
        for (var i = 0; i < 4; i++)
            results.Add(await RegisterFavoriteAsync(client, evt, first, second, third));

        Assert.Equal([(first, "101", true), (second, "102", true), (third, null, true), (null, null, false)], results.Select(Placement));
        // Sem vaga: entra sem função, com as de interesse em ordem para a coordenação.
        Assert.Equal([first, second, third], results[3].GetProperty("preferredRoles").EnumerateArray().Select(r => (Guid?)r.Id()).OfType<Guid>());
        Assert.True(results[3].GetProperty("isFavorite").GetBoolean());
    }

    [Fact]
    public async Task Role_without_defined_vacancy_is_skipped_and_people_already_placed_count()
    {
        using var client = fixture.CreateClient();
        var (undefined, crowded, free) = await RolesAsync(client);
        var evt = await NewEventAsync(client);
        await SetPositionsAsync(client, evt.Id, (crowded, 1), (free, 1));
        (await TestData.AddStaffAsync(client, evt.Id,
            new { fullName = "Pessoa Fictícia", cpf = TestData.NewCpf(), roleId = crowded, room = (string?)null, notes = (string?)null })).EnsureSuccessStatusCode();

        var member = await RegisterFavoriteAsync(client, evt, undefined, crowded, free);

        Assert.Equal((free, null, true), Placement(member));
    }

    [Fact]
    public async Task Non_favorite_enters_without_role_and_shows_the_preferences()
    {
        using var client = fixture.CreateClient();
        var (first, second, _) = await RolesAsync(client);
        var evt = await NewEventAsync(client);
        await SetPositionsAsync(client, evt.Id, (first, 5));
        var cpf = await SignUpAsync(first, null, second);

        await RegisterAsync(evt, cpf);
        var member = await StaffAsync(client, evt.Id, cpf);

        Assert.Equal((null, null, false), Placement(member));
        Assert.Equal([first, second], member.GetProperty("preferredRoles").EnumerateArray().Select(r => r.Id()));
        Assert.False(member.GetProperty("isFavorite").GetBoolean());
    }

    [Fact]
    public async Task Favorite_already_in_the_event_is_not_changed()
    {
        using var client = fixture.CreateClient();
        var (first, second, third) = await RolesAsync(client);
        var evt = await NewEventAsync(client);
        await SetPositionsAsync(client, evt.Id, (first, 1));
        var cpf = await SignUpAsync(first, second, third);
        await RegisterAsync(evt, cpf);
        await SetFavoriteAsync(client, cpf, true);

        await RegisterAsync(evt, cpf);

        Assert.Equal((null, null, false), Placement(await StaffAsync(client, evt.Id, cpf)));
    }

    [Fact]
    public async Task Simultaneous_favorites_do_not_share_the_last_vacancy()
    {
        using var client = fixture.CreateClient();
        var (first, _, _) = await RolesAsync(client);
        var evt = await NewEventAsync(client);
        await SetPositionsAsync(client, evt.Id, (first, 1));
        var cpfs = new List<string>();
        for (var i = 0; i < 5; i++)
        {
            cpfs.Add(await SignUpAsync(first, null, null));
            await SetFavoriteAsync(client, cpfs[i], true);
        }

        await Task.WhenAll(cpfs.Select(cpf => RegisterAsync(evt, cpf)));

        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
        {
            var staff = await dbContext.EventStaffMembers.AsNoTracking().Where(s => s.EventId == evt.Id).ToListAsync();
            Assert.Equal(5, staff.Count);
            Assert.Equal(first, Assert.Single(staff, s => s.IsAllocated).RoleId);
        });
    }

    [Fact]
    public async Task Base_lists_preferences_in_order_and_filters_favorites()
    {
        using var client = fixture.CreateClient();
        var (first, second, third) = await RolesAsync(client);
        var cpf = await SignUpAsync(first, second, third);
        var other = await SignUpAsync(first, null, null);

        var marked = await SetFavoriteAsync(client, cpf, true);
        var again = await SetFavoriteAsync(client, cpf, true);
        var favorites = await BaseAsync(client, $"favorite=true&preferredRoleId={third}");
        var others = await BaseAsync(client, $"favorite=false&preferredRoleId={first}");
        (await SetFavoriteAsync(client, cpf, false)).EnsureSuccessStatusCode();
        var none = await BaseAsync(client, $"favorite=true&preferredRoleId={first}");

        Assert.Equal(HttpStatusCode.NoContent, marked.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, again.StatusCode);
        var person = Assert.Single(favorites);
        Assert.Equal([first, second, third], person.GetProperty("preferredRoles").EnumerateArray().Select(r => r.Id()));
        Assert.Equal(other, Assert.Single(others).GetProperty("cpf").GetString());
        Assert.Empty(none);
    }

    [Fact]
    public async Task Repeated_preferences_are_refused_and_deleting_a_role_only_removes_it_from_the_list()
    {
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var (first, second, third) = await RolesAsync(client);

        var repeated = await anonymous.PostAsJsonAsync(await fixture.SignUpPathAsync(), SignUpBody(TestData.NewCpf(), first, second, first));
        var cpf = await SignUpAsync(first, second, third);
        (await client.DeleteAsync($"/api/v1/roles/{first}")).EnsureSuccessStatusCode();
        var person = Assert.Single(await BaseAsync(client, $"search={cpf}"));

        Assert.Equal(HttpStatusCode.BadRequest, repeated.StatusCode);
        Assert.Equal([second, third], person.GetProperty("preferredRoles").EnumerateArray().Select(r => r.Id()));
    }

    [Fact]
    public async Task Event_positions_validate_version_roles_and_block_role_deletion()
    {
        using var client = fixture.CreateClient();
        var (role, _, _) = await RolesAsync(client);
        var evt = await NewEventAsync(client);
        var path = $"/api/v1/events/{evt.Id}/positions";
        var version = (await client.GetFromJsonAsync<JsonElement>(path)).Id("version");
        object Body(Guid v, params (Guid Role, int Quantity)[] items) =>
            new { positions = items.Select(i => new { roleId = i.Role, quantity = i.Quantity }), expectedVersion = v };

        var zero = await client.PutAsJsonAsync(path, Body(version, (role, 0)));
        var repeated = await client.PutAsJsonAsync(path, Body(version, (role, 1), (role, 2)));
        var unknown = await client.PutAsJsonAsync(path, Body(version, (Guid.CreateVersion7(), 1)));
        var saved = await client.PutAsJsonAsync(path, Body(version, (role, 3)));
        var stale = await client.PutAsJsonAsync(path, Body(version, (role, 9)));
        var deleteRole = await client.DeleteAsync($"/api/v1/roles/{role}");
        var stored = await client.GetFromJsonAsync<JsonElement>(path);
        var deleteEvent = await client.DeleteAsync($"/api/v1/events/{evt.Id}");

        Assert.All([zero, repeated, unknown], r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, deleteRole.StatusCode);
        Assert.Equal(3, Assert.Single(stored.GetProperty("positions").EnumerateArray()).GetProperty("quantity").GetInt32());
        Assert.Equal(HttpStatusCode.NoContent, deleteEvent.StatusCode);
    }

    [Fact]
    public async Task Favorite_and_positions_of_another_tenant_are_not_reachable()
    {
        var other = await fixture.CreateTenantAsync();
        var now = DateTimeOffset.UtcNow;
        var evt = Domain.Events.Event.Create(other, "Evento de outra empresa", new DateOnly(2026, 12, 1), null, now).Value;
        var person = Collaborator.SignUp(other, new CollaboratorData("Pessoa de Outra Empresa", TestData.NewCpf(), "(96) 99123-4567", null,
            "68900-000", "Rua Original", "1", null, "Centro", "Macapá", "AP", null), consentAccepted: true, now).Value;
        await fixture.InTenantAsync(other, async dbContext =>
        {
            dbContext.AddRange(evt, person, TenantCollaborator.SignUp(other, person.Id, null, true, now).Value);
            await dbContext.SaveChangesAsync();
        });
        using var client = fixture.CreateClient();

        HttpResponseMessage[] responses =
        [
            await client.PutAsJsonAsync($"/api/v1/collaborators/{person.Id}/favorite", new { isFavorite = true }),
            await client.GetAsync($"/api/v1/events/{evt.Id}/positions"),
            await client.PutAsJsonAsync($"/api/v1/events/{evt.Id}/positions", new { positions = Array.Empty<object>(), expectedVersion = evt.Version }),
        ];

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        await fixture.InTenantAsync(other, async dbContext =>
        {
            Assert.False((await dbContext.TenantCollaborators.AsNoTracking().SingleAsync(l => l.CollaboratorId == person.Id)).IsFavorite);
            Assert.Equal(evt.Version, (await dbContext.Events.AsNoTracking().SingleAsync(e => e.Id == evt.Id)).Version);
        });
    }

    private sealed record NewEvent(Guid Id, string Code);

    private static async Task<Guid> NewRoleAsync(HttpClient client) => (await TestData.CreateRoleAsync(client, "Função de teste")).Id();

    private static async Task<(Guid First, Guid Second, Guid Third)> RolesAsync(HttpClient client) =>
        (await NewRoleAsync(client), await NewRoleAsync(client), await NewRoleAsync(client));

    private static async Task<NewEvent> NewEventAsync(HttpClient client)
    {
        var id = (await TestData.CreateEventAsync(client)).Id();
        var empty = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{id}/registration");
        var issued = await client.PostAsJsonAsync($"/api/v1/events/{id}/registration/link", new { keepCode = false, expectedVersion = empty.Id("version") });
        issued.EnsureSuccessStatusCode();
        var link = await issued.Content.ReadFromJsonAsync<JsonElement>();
        return new NewEvent(id, link.GetProperty("code").GetString()!);
    }

    private static async Task AddRoomAsync(HttpClient client, Guid eventId, string number, params (Guid Role, int Quantity)[] positions) =>
        (await client.PostAsJsonAsync($"/api/v1/events/{eventId}/rooms",
            new { number, participants = 10, positions = positions.Select(p => new { roleId = p.Role, quantity = p.Quantity }) })).EnsureSuccessStatusCode();

    private static async Task SetPositionsAsync(HttpClient client, Guid eventId, params (Guid Role, int Quantity)[] positions)
    {
        var path = $"/api/v1/events/{eventId}/positions";
        var version = (await client.GetFromJsonAsync<JsonElement>(path)).Id("version");
        (await client.PutAsJsonAsync(path,
            new { positions = positions.Select(p => new { roleId = p.Role, quantity = p.Quantity }), expectedVersion = version })).EnsureSuccessStatusCode();
    }

    private async Task<string> SignUpAsync(Guid? first, Guid? second, Guid? third)
    {
        using var anonymous = fixture.CreateAnonymousClient();
        var cpf = TestData.NewCpf();
        (await anonymous.PostAsJsonAsync(await fixture.SignUpPathAsync(), SignUpBody(cpf, first, second, third))).EnsureSuccessStatusCode();
        return cpf;
    }

    private static async Task<HttpResponseMessage> SetFavoriteAsync(HttpClient client, string cpf, bool favorite)
    {
        var person = Assert.Single(await BaseAsync(client, $"search={cpf}"));
        return await client.PutAsJsonAsync($"/api/v1/collaborators/{person.Id()}/favorite", new { isFavorite = favorite });
    }

    private async Task RegisterAsync(NewEvent evt, string cpf)
    {
        using var anonymous = fixture.CreateAnonymousClient();
        (await anonymous.PostAsJsonAsync($"/api/v1/event-links/{evt.Code}/registrations", new { cpf, consentAccepted = true, website = "" })).EnsureSuccessStatusCode();
    }

    private async Task<JsonElement> RegisterFavoriteAsync(HttpClient client, NewEvent evt, Guid first, Guid second, Guid third)
    {
        var cpf = await SignUpAsync(first, second, third);
        (await SetFavoriteAsync(client, cpf, true)).EnsureSuccessStatusCode();
        await RegisterAsync(evt, cpf);
        return await StaffAsync(client, evt.Id, cpf);
    }

    private static async Task<JsonElement> StaffAsync(HttpClient client, Guid eventId, string cpf) =>
        Assert.Single((await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?search={cpf}")).GetProperty("items").EnumerateArray());

    private static async Task<JsonElement[]> BaseAsync(HttpClient client, string query) =>
        (await client.GetFromJsonAsync<JsonElement>($"/api/v1/collaborators?{query}")).GetProperty("items").EnumerateArray().ToArray();

    private static (Guid? Role, string? Room, bool Allocated) Placement(JsonElement member) =>
        (member.GetProperty("roleId").ValueKind == JsonValueKind.Null ? null : member.Id("roleId"),
            member.GetProperty("room").GetString(), member.GetProperty("allocated").GetBoolean());

    private static object SignUpBody(string cpf, Guid? first, Guid? second, Guid? third) => new
    {
        fullName = "Pessoa Fictícia",
        cpf,
        phone = "(96) 99999-0000",
        preferredRoleId = first,
        secondRoleId = second,
        thirdRoleId = third,
        postalCode = "68900-000",
        street = "Rua Fictícia",
        number = "200",
        complement = (string?)null,
        district = "Centro",
        city = "Macapá",
        state = "AP",
        notes = (string?)null,
        consentAccepted = true,
        website = (string?)null,
    };
}
