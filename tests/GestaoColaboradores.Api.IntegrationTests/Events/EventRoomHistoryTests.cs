using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.IntegrationTests.Events;

/// <summary>Histórico da sala: criação, mudanças da sala e das vagas, entrada e saída de pessoas e mudanças de quem está nela.</summary>
[Collection(ApiCollection.Name)]
public sealed class EventRoomHistoryTests(ApiFixture fixture)
{
    [Fact]
    public async Task Room_changes_and_people_in_the_room_are_recorded_field_by_field()
    {
        using var client = fixture.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var room = await CreateRoomAsync(client, eventId, "101");
        var extra = await TestData.CreateRoleAsync(client, "Ledor de teste");
        var chief = room.GetProperty("positions")[0].Id("roleId");
        var cpf = TestData.NewCpf();

        var updated = await client.PutAsJsonAsync($"{RoomsPath(eventId)}/{room.Id()}", new
        {
            room = new { number = "101", participants = 45, block = "B", positions = new[] { new { roleId = chief, quantity = 2 }, new { roleId = extra.Id(), quantity = 1 } } },
            expectedVersion = room.Id("version"),
        });
        updated.EnsureSuccessStatusCode();
        var member = await (await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa da Sala", cpf, room = "101", roleId = chief }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var attendance = await (await client.PutAsJsonAsync($"/api/v1/events/{eventId}/staff/{member.Id()}/attendance",
            new { attendance = "Present", expectedVersion = member.Id("version") })).Content.ReadFromJsonAsync<JsonElement>();
        var allocation = await (await client.PutAsJsonAsync($"/api/v1/events/{eventId}/staff/{member.Id()}/allocation",
            new { allocated = true, expectedVersion = attendance.Id("version") })).Content.ReadFromJsonAsync<JsonElement>();
        (await client.PutAsJsonAsync($"/api/v1/events/{eventId}/staff/{member.Id()}",
            new { fullName = "Pessoa da Sala", cpf, roleId = chief, room = "999", notes = "trocou", expectedVersion = allocation.Id("version") })).EnsureSuccessStatusCode();

        var history = await HistoryAsync(client, eventId, room.Id());

        // Do mais recente ao mais antigo; a criação é o primeiro registro.
        Assert.Equal(
        [
            "StaffLeft|Role|Chefe de sala|",
            "StaffChanged|Allocated|Não|Sim",
            "StaffChanged|Attendance|Não informado|Presente",
            "StaffEntered|Role||Chefe de sala",
            "PositionRemoved|Fiscal de sala|1|",
            "PositionChanged|Chefe de sala|1|2",
            $"PositionAdded|{extra.GetProperty("name").GetString()}||1",
            "RoomChanged|Block||B",
            "RoomChanged|Participants|40|45",
            "RoomCreated|||",
        ], history.Select(Line));
        Assert.All(history.Take(4), h => Assert.Equal(cpf, h.GetProperty("staffCpf").GetString()));
        Assert.All(history, h => Assert.Equal(TestAuth.DisplayName, h.GetProperty("actorName").GetString()));
    }

    [Fact]
    public async Task Renumbering_does_not_move_people_and_deletion_keeps_the_history()
    {
        using var client = fixture.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var room = await CreateRoomAsync(client, eventId, "101");
        var chief = room.GetProperty("positions")[0].Id("roleId");
        (await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Fictícia", cpf = TestData.NewCpf(), room = "101", roleId = chief })).EnsureSuccessStatusCode();
        (await client.PutAsJsonAsync($"{RoomsPath(eventId)}/{room.Id()}", new
        {
            room = new { number = "201", participants = 40, positions = new[] { new { roleId = chief, quantity = 2 } } },
            expectedVersion = room.Id("version"),
        })).EnsureSuccessStatusCode();
        (await client.DeleteAsync($"{RoomsPath(eventId)}/{room.Id()}")).EnsureSuccessStatusCode();

        var history = await HistoryAsync(client, eventId, room.Id());

        Assert.Equal(["RoomDeleted|||", "PositionRemoved|Fiscal de sala|1|", "PositionChanged|Chefe de sala|1|2", "RoomChanged|Number|101|201",
            "StaffEntered|Role||Chefe de sala", "RoomCreated|||"], history.Select(Line));
        Assert.Equal("201", history[0].GetProperty("roomNumber").GetString());
    }

    [Fact]
    public async Task Public_link_actor_typed_rooms_and_event_deletion()
    {
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var eventId = (await TestData.CreateEventAsync(client, "Evento de histórico")).Id();
        var room = await CreateRoomAsync(client, eventId, "101");
        var chief = room.GetProperty("positions")[0].Id("roleId");
        // Sala digitada fora das cadastradas não tem histórico; a pessoa entra no histórico ao ir para a 101.
        var member = await (await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Fictícia", cpf = TestData.NewCpf(), room = "999" }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var cpf = TestData.NewCpf();
        await SignUpAsync(anonymous, cpf, chief);
        await fixture.InTenantAsync(DefaultTenant.Id, dbContext =>
            dbContext.TenantCollaborators.Where(l => dbContext.Collaborators.Any(c => c.Id == l.CollaboratorId && c.Cpf == Domain.People.Cpf.FromPersisted(cpf)))
                .ExecuteUpdateAsync(set => set.SetProperty(l => l.IsFavorite, true)));
        var registration = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/registration");
        var link = await (await client.PostAsJsonAsync($"/api/v1/events/{eventId}/registration/link",
            new { keepCode = false, expectedVersion = registration.Id("version") })).Content.ReadFromJsonAsync<JsonElement>();
        (await anonymous.PostAsJsonAsync($"/api/v1/event-links/{link.GetProperty("code").GetString()}/registrations",
            new { cpf, consentAccepted = true, website = "" })).EnsureSuccessStatusCode();

        var history = await HistoryAsync(client, eventId, room.Id());
        Assert.Equal("Link de inscrição", history[0].GetProperty("actorName").GetString());
        Assert.Equal("StaffEntered", history[0].GetProperty("action").GetString());
        Assert.Equal(2, history.Length);

        var staff = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?pageSize=100");
        foreach (var item in staff.GetProperty("items").EnumerateArray())
            (await client.DeleteAsync($"/api/v1/events/{eventId}/staff/{item.Id()}")).EnsureSuccessStatusCode();
        var deleted = await client.DeleteAsync($"/api/v1/events/{eventId}");

        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Equal("999", member.GetProperty("room").GetString());
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
            Assert.False(await dbContext.EventRoomHistory.AnyAsync(h => h.EventId == eventId)));
    }

    [Fact]
    public async Task History_of_another_tenant_is_not_reachable()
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
            Assert.Equal(1, await dbContext.EventRoomHistory.CountAsync(h => h.RoomId == room.Id));
        });
        using var client = fixture.CreateClient();
        var ownEvent = (await TestData.CreateEventAsync(client)).Id();

        var foreign = await client.GetAsync($"{RoomsPath(evt.Id)}/{room.Id}/history");
        var crossed = await client.GetFromJsonAsync<JsonElement>($"{RoomsPath(ownEvent)}/{room.Id}/history");

        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        Assert.Empty(crossed.GetProperty("items").EnumerateArray());
    }

    private static string RoomsPath(Guid eventId) => $"/api/v1/events/{eventId}/rooms";

    private static async Task<JsonElement> CreateRoomAsync(HttpClient client, Guid eventId, string number)
    {
        var response = await client.PostAsJsonAsync(RoomsPath(eventId), new { number, participants = 40 });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<JsonElement[]> HistoryAsync(HttpClient client, Guid eventId, Guid roomId) =>
        (await client.GetFromJsonAsync<JsonElement>($"{RoomsPath(eventId)}/{roomId}/history?pageSize=100")).GetProperty("items").EnumerateArray().ToArray();

    private static string Line(JsonElement entry) =>
        string.Join('|', entry.GetProperty("action").GetString(), entry.GetProperty("field").GetString(), entry.GetProperty("oldValue").GetString(),
            entry.GetProperty("newValue").GetString());

    private async Task SignUpAsync(HttpClient anonymous, string cpf, Guid roleId) =>
        (await anonymous.PostAsJsonAsync(await fixture.SignUpPathAsync(), new
        {
            fullName = "Pessoa Favorita", cpf, phone = "(96) 99999-0000", preferredRoleId = roleId, postalCode = "68900-000", street = "Rua", number = "1",
            district = "Centro", city = "Macapá", state = "AP", consentAccepted = true,
        })).EnsureSuccessStatusCode();
}
