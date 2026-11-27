using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.IntegrationTests.Events;

/// <summary>Salas do evento: vagas padrão, cadastro junto com o evento, ligação pelo número e isolamento.</summary>
[Collection(ApiCollection.Name)]
public sealed class EventRoomsTests(ApiFixture fixture)
{
    [Fact]
    public async Task Event_is_created_with_rooms_that_start_with_the_default_positions()
    {
        using var client = fixture.CreateClient();

        var response = await CreateEventAsync(client, Room("101", 40), Room("102", 35));
        var evt = await response.Content.ReadFromJsonAsync<JsonElement>();
        var rooms = await RoomsAsync(client, evt.Id());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(2, evt.GetProperty("roomCount").GetInt32());
        Assert.Equal(75, evt.GetProperty("participantCount").GetInt32());
        Assert.Equal(["101", "102"], rooms.Select(r => r.GetProperty("number").GetString()));
        var searched = await client.GetFromJsonAsync<JsonElement>($"{RoomsPath(evt.Id())}?search=02");
        Assert.Equal("102", Assert.Single(searched.GetProperty("items").EnumerateArray()).GetProperty("number").GetString());
        Assert.All(rooms, room => Assert.Equal(["Chefe de sala:1:0", "Fiscal de sala:1:0"], Positions(room)));
        Assert.Equal("Regular", rooms[0].GetProperty("serviceType").GetString());
        var stored = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{evt.Id()}");
        Assert.Equal(75, stored.GetProperty("participantCount").GetInt32());
    }

    [Fact]
    public async Task Invalid_rooms_create_neither_event_nor_rooms()
    {
        using var client = fixture.CreateClient();
        var name = TestData.Unique("Evento recusado");

        var repeated = await CreateEventAsync(client, name, Room("101", 40), Room(" 101 ", 10));
        var withoutNumber = await CreateEventAsync(client, name, Room("", 40));
        var zero = await CreateEventAsync(client, name, Room("101", 0));
        var found = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events?search={Uri.EscapeDataString(name)}");

        Assert.All([repeated, withoutNumber, zero], r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
        Assert.Empty(found.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task Room_accepts_other_roles_and_shows_people_by_the_typed_number()
    {
        using var client = fixture.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var chief = await RoleIdAsync(client, "Chefe de sala");
        var reader = await TestData.CreateRoleAsync(client, "Ledor extra");
        var created = await client.PostAsJsonAsync(RoomsPath(eventId), new
        {
            number = "Sala A",
            participants = 20,
            block = "Bloco B",
            floor = "1º",
            serviceType = "Specialized",
            notes = "Acessível",
            positions = new[] { new { roleId = chief, quantity = 1 }, new { roleId = reader.Id(), quantity = 2 } },
        });
        await AddStaffAsync(client, eventId, "sala a", chief);
        await AddStaffAsync(client, eventId, "SALA  A", reader.Id());

        var room = Assert.Single(await RoomsAsync(client, eventId));
        var deleteRole = await client.DeleteAsync($"/api/v1/roles/{reader.Id()}");

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal("Specialized", room.GetProperty("serviceType").GetString());
        Assert.Equal("Bloco B", room.GetProperty("block").GetString());
        Assert.Contains("Chefe de sala:1:1", Positions(room));
        Assert.Contains($"{reader.GetProperty("name").GetString()}:2:1", Positions(room));
        Assert.Equal(2, room.GetProperty("staff").GetArrayLength());
        Assert.Equal(HttpStatusCode.Conflict, deleteRole.StatusCode);
    }

    [Fact]
    public async Task Room_must_keep_two_positions_distinct_roles_and_unique_number()
    {
        using var client = fixture.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var chief = await RoleIdAsync(client, "Chefe de sala");
        (await client.PostAsJsonAsync(RoomsPath(eventId), Room("101", 10))).EnsureSuccessStatusCode();

        var duplicate = await client.PostAsJsonAsync(RoomsPath(eventId), Room("101", 10));
        var single = await PostPositionsAsync(client, eventId, (chief, 1));
        var repeated = await PostPositionsAsync(client, eventId, (chief, 1), (chief, 1));
        var unknown = await PostPositionsAsync(client, eventId, (Guid.CreateVersion7(), 2));

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.All([single, repeated, unknown], r => Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode));
        Assert.Single(await RoomsAsync(client, eventId));
    }

    [Fact]
    public async Task Typed_room_outside_the_registered_ones_is_flagged_until_registered()
    {
        using var client = fixture.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        await AddStaffAsync(client, eventId, "999", null);
        await AddStaffAsync(client, eventId, null, null);

        // Evento sem salas cadastradas não sinaliza nada (eventos anteriores ao cadastro de salas).
        var before = await StaffAsync(client, eventId);
        (await client.PostAsJsonAsync(RoomsPath(eventId), Room("101", 10))).EnsureSuccessStatusCode();
        var flagged = await StaffAsync(client, eventId, "?unregisteredRoom=true");
        var typed = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff/rooms");
        var fromStaff = await client.PostAsync(RoomsPath(eventId) + "/from-staff", null);
        var again = await client.PostAsync(RoomsPath(eventId) + "/from-staff", null);
        var after = await StaffAsync(client, eventId, "?unregisteredRoom=true");

        Assert.All(before, m => Assert.False(m.GetProperty("roomUnregistered").GetBoolean()));
        Assert.Equal("999", Assert.Single(flagged).GetProperty("room").GetString());
        Assert.False(Assert.Single(typed.GetProperty("items").EnumerateArray()).GetProperty("registered").GetBoolean());
        Assert.Equal(1, (await fromStaff.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("created").GetInt32());
        Assert.Equal(0, (await again.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("created").GetInt32());
        Assert.Empty(after);
        Assert.Contains("Fiscal de sala:1:0", Positions((await RoomsAsync(client, eventId))[1]));
    }

    [Fact]
    public async Task Renumbering_moves_people_and_stale_version_changes_nothing()
    {
        using var client = fixture.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        (await client.PostAsJsonAsync(RoomsPath(eventId), Room("101", 10))).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync(RoomsPath(eventId), Room("202", 10))).EnsureSuccessStatusCode();
        await AddStaffAsync(client, eventId, "101", null);
        var room = (await RoomsAsync(client, eventId))[0];
        var path = $"{RoomsPath(eventId)}/{room.Id()}";
        var chief = await RoleIdAsync(client, "Chefe de sala");
        object Body(string number, Guid version) => new
        {
            room = new { number, participants = 12, positions = new[] { new { roleId = chief, quantity = 3 } } },
            expectedVersion = version,
        };

        var taken = await client.PutAsJsonAsync(path, Body("202", room.Id("version")));
        var updated = await client.PutAsJsonAsync(path, Body("303", room.Id("version")));
        var stale = await client.PutAsJsonAsync(path, Body("404", room.Id("version")));
        var member = Assert.Single(await StaffAsync(client, eventId));

        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal("303", member.GetProperty("room").GetString());
        Assert.False(member.GetProperty("roomUnregistered").GetBoolean());
        var changed = (await RoomsAsync(client, eventId))[1];
        Assert.Equal(["Chefe de sala:3:0"], Positions(changed));
        Assert.Single(changed.GetProperty("staff").EnumerateArray());
    }

    [Fact]
    public async Task Deleting_a_room_keeps_people_and_an_event_without_people_is_deleted_with_its_rooms()
    {
        using var client = fixture.CreateClient();
        var eventId = (await (await CreateEventAsync(client, Room("101", 10), Room("102", 10))).Content.ReadFromJsonAsync<JsonElement>()).Id();
        await AddStaffAsync(client, eventId, "101", null);
        var room = (await RoomsAsync(client, eventId))[0];

        var deleteRoom = await client.DeleteAsync($"{RoomsPath(eventId)}/{room.Id()}");
        var member = Assert.Single(await StaffAsync(client, eventId));
        var blocked = await client.DeleteAsync($"/api/v1/events/{eventId}");
        (await client.DeleteAsync($"/api/v1/events/{eventId}/staff/{member.Id()}")).EnsureSuccessStatusCode();
        var deleteEvent = await client.DeleteAsync($"/api/v1/events/{eventId}");

        Assert.Equal(HttpStatusCode.NoContent, deleteRoom.StatusCode);
        Assert.True(member.GetProperty("roomUnregistered").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleteEvent.StatusCode);
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
            Assert.False(await dbContext.EventRooms.AnyAsync(r => r.EventId == eventId)));
    }

    [Fact]
    public async Task Rooms_of_another_tenant_are_not_found_and_stay_unchanged()
    {
        var other = await fixture.CreateTenantAsync();
        var now = DateTimeOffset.UtcNow;
        var evt = Event.Create(other, "Evento de outra empresa", new DateOnly(2026, 12, 1), null, now).Value;
        var role = Domain.Roles.StaffRole.Create(other, "Função alheia", null, now).Value;
        var room = EventRoom.Create(other, evt.Id, new EventRoomData("101", 10, null, null, RoomServiceType.Regular, null, [new RoomPositionData(role.Id, 2)]), now).Value;
        await fixture.InTenantAsync(other, async dbContext =>
        {
            dbContext.AddRange(evt, role, room);
            await dbContext.SaveChangesAsync();
        });
        using var client = fixture.CreateClient();
        var ownEvent = (await TestData.CreateEventAsync(client)).Id();

        HttpResponseMessage[] notFound =
        [
            await client.GetAsync(RoomsPath(evt.Id)),
            await client.PostAsJsonAsync(RoomsPath(evt.Id), Room("102", 10)),
            await client.PostAsync(RoomsPath(evt.Id) + "/from-staff", null),
            await client.PutAsJsonAsync($"{RoomsPath(evt.Id)}/{room.Id}", new { room = Room("999", 1), expectedVersion = room.Version }),
            await client.PutAsJsonAsync($"{RoomsPath(ownEvent)}/{room.Id}", new { room = Room("999", 1), expectedVersion = room.Version }),
            await client.DeleteAsync($"{RoomsPath(evt.Id)}/{room.Id}"),
        ];
        var foreignRole = await PostPositionsAsync(client, ownEvent, (role.Id, 2));

        Assert.All(notFound, r => Assert.Equal(HttpStatusCode.NotFound, r.StatusCode));
        Assert.Equal(HttpStatusCode.BadRequest, foreignRole.StatusCode);
        await fixture.InTenantAsync(other, async dbContext =>
        {
            var stored = await dbContext.EventRooms.AsNoTracking().Include(r => r.Positions).SingleAsync(r => r.EventId == evt.Id);
            Assert.Equal(room.Version, stored.Version);
            Assert.Equal(2, Assert.Single(stored.Positions).Quantity);
        });
    }

    private static string RoomsPath(Guid eventId) => $"/api/v1/events/{eventId}/rooms";

    private static object Room(string number, int participants) => new { number, participants };

    private static Task<HttpResponseMessage> CreateEventAsync(HttpClient client, params object[] rooms) =>
        CreateEventAsync(client, "Evento com salas", rooms);

    private static Task<HttpResponseMessage> CreateEventAsync(HttpClient client, string name, params object[] rooms) =>
        client.PostAsJsonAsync("/api/v1/events", new { name, date = "2026-12-05", location = (string?)null, rooms });

    private static Task<HttpResponseMessage> PostPositionsAsync(HttpClient client, Guid eventId, params (Guid RoleId, int Quantity)[] positions) =>
        client.PostAsJsonAsync(RoomsPath(eventId),
            new { number = "500", participants = 10, positions = positions.Select(p => new { roleId = p.RoleId, quantity = p.Quantity }) });

    private static async Task AddStaffAsync(HttpClient client, Guid eventId, string? room, Guid? roleId) =>
        (await TestData.AddStaffAsync(client, eventId,
            new { fullName = "Pessoa Fictícia", cpf = TestData.NewCpf(), roleId, room, notes = (string?)null })).EnsureSuccessStatusCode();

    private static async Task<JsonElement[]> RoomsAsync(HttpClient client, Guid eventId) =>
        (await client.GetFromJsonAsync<JsonElement>(RoomsPath(eventId))).GetProperty("items").EnumerateArray().ToArray();

    private static async Task<JsonElement[]> StaffAsync(HttpClient client, Guid eventId, string query = "") =>
        (await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff{query}")).GetProperty("items").EnumerateArray().ToArray();

    private static string[] Positions(JsonElement room) =>
        room.GetProperty("positions").EnumerateArray()
            .Select(p => $"{p.GetProperty("roleName").GetString()}:{p.GetProperty("quantity").GetInt32()}:{p.GetProperty("filled").GetInt32()}")
            .ToArray();

    private static async Task<Guid> RoleIdAsync(HttpClient client, string name)
    {
        var roles = await client.GetFromJsonAsync<JsonElement>($"/api/v1/roles?pageSize=100&search={Uri.EscapeDataString(name)}");
        return roles.GetProperty("items").EnumerateArray().Single(r => r.GetProperty("name").GetString() == name).Id();
    }
}
