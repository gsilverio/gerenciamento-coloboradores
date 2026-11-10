using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace GestaoColaboradores.Api.IntegrationTests.Events;

[Collection(ApiCollection.Name)]
public sealed class EventStaffTests(ApiFixture fixture)
{
    [Fact]
    public async Task Add_staff_member_with_masked_cpf_stores_digits_room_and_pending_attendance()
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var role = await TestData.CreateRoleAsync(client, "Ledor – Espanhol");
        var cpf = TestData.NewCpf();

        var response = await TestData.AddStaffAsync(client, eventId, new
        {
            fullName = "Pessoa  Ledora Fictícia",
            cpf = TestData.Masked(cpf),
            roleId = role.Id(),
            room = " 112 ",
            notes = "Certificado de ledor",
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var member = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Pessoa Ledora Fictícia", member.GetProperty("fullName").GetString());
        Assert.Equal(cpf, member.GetProperty("cpf").GetString());
        Assert.Equal(role.Id(), member.Id("roleId"));
        Assert.Equal(role.GetProperty("name").GetString(), member.GetProperty("roleName").GetString());
        Assert.Equal("112", member.GetProperty("room").GetString());
        Assert.Equal("Pending", member.GetProperty("attendance").GetString());

        var summary = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}");
        Assert.Equal(1, summary.GetProperty("staffCount").GetInt32());
        Assert.Equal(1, summary.GetProperty("roomCount").GetInt32());
        Assert.Equal(1, summary.GetProperty("pendingCount").GetInt32());
    }

    [Theory]
    [InlineData("123.456.789-00", "CPF inválido.")]
    [InlineData("111.111.111-11", "CPF inválido.")]
    [InlineData("1234", "CPF deve conter 11 dígitos.")]
    public async Task Invalid_cpf_returns_400(string cpf, string message)
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var role = await TestData.CreateRoleAsync(client);

        var response = await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Fictícia", cpf, roleId = role.Id() });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(message, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Same_cpf_twice_in_event_returns_409_but_is_allowed_in_another_event()
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var otherEventId = (await TestData.CreateEventAsync(client)).Id();
        var roleId = (await TestData.CreateRoleAsync(client)).Id();
        var cpf = TestData.NewCpf();
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Fictícia", cpf, roleId });

        var duplicate = await TestData.AddStaffAsync(client, eventId, new { fullName = "Outra Pessoa", cpf = TestData.Masked(cpf), roleId });
        var otherEvent = await TestData.AddStaffAsync(client, otherEventId, new { fullName = "Pessoa Fictícia", cpf, roleId });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.Created, otherEvent.StatusCode);
    }

    [Theory]
    [InlineData("""{"fullName":"Pessoa Fictícia","cpf":"CPF","roleId":"00000000-0000-0000-0000-000000000000"}""")]
    [InlineData("""{"fullName":"Pessoa Fictícia","cpf":"CPF","roleId":"0195f0d4-0000-7000-8000-000000000000"}""")]
    public async Task Empty_or_unknown_role_is_rejected(string json)
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        using var content = new StringContent(json.Replace("CPF", TestData.NewCpf()), Encoding.UTF8, "application/json");

        var response = await client.PostAsync($"/api/v1/events/{eventId}/staff", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var list = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff");
        Assert.Equal(0, list.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Member_without_role_is_accepted_listed_last_and_filterable()
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var roleId = (await TestData.CreateRoleAsync(client)).Id();
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Ana Sem Função", cpf = TestData.NewCpf() });
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Zeca Com Função", cpf = TestData.NewCpf(), roleId });

        var all = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff");
        var withoutRole = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?withoutRole=true");
        var summary = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}");

        Assert.Equal(["Zeca Com Função", "Ana Sem Função"], Names(all));
        Assert.Equal(JsonValueKind.Null, all.GetProperty("items")[1].GetProperty("roleId").ValueKind);
        Assert.Equal(["Ana Sem Função"], Names(withoutRole));
        Assert.Equal(1, summary.GetProperty("withoutRoleCount").GetInt32());
    }

    [Fact]
    public async Task Numeric_attendance_is_rejected()
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var member = await (await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Fictícia", cpf = TestData.NewCpf(), roleId = (await TestData.CreateRoleAsync(client)).Id() }))
            .Content.ReadFromJsonAsync<JsonElement>();
        using var content = new StringContent($$"""{"attendance":1,"expectedVersion":"{{member.GetProperty("version").GetGuid()}}"}""", Encoding.UTF8, "application/json");

        var response = await client.PutAsync($"/api/v1/events/{eventId}/staff/{member.Id()}/attendance", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_filters_and_orders_by_room_then_role_then_name()
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var chief = (await TestData.CreateRoleAsync(client, "A Chefe")).Id();
        var proctor = (await TestData.CreateRoleAsync(client, "B Fiscal")).Id();
        var floater = (await TestData.CreateRoleAsync(client, "C Volante")).Id();
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Zélia Fiscal", cpf = TestData.NewCpf(), roleId = proctor, room = "201" });
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Ângela Chefe", cpf = TestData.NewCpf(), roleId = chief, room = "101" });
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Bruno Volante", cpf = TestData.NewCpf(), roleId = floater });
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Carla Fiscal", cpf = TestData.NewCpf(), roleId = proctor, room = "101" });
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Dora Reserva", cpf = TestData.NewCpf(), roleId = proctor, room = "1010" });

        var all = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff");
        var proctors = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?roleId={proctor}");
        var byName = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?search=angela");
        var byRoom = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?room=101");
        var withoutRoom = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?withoutRoom=true");
        var rooms = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff/rooms");

        Assert.Equal(["Ângela Chefe", "Carla Fiscal", "Zélia Fiscal", "Dora Reserva", "Bruno Volante"], Names(all));
        Assert.Equal(["Carla Fiscal", "Zélia Fiscal", "Dora Reserva"], Names(proctors));
        Assert.Equal(["Ângela Chefe"], Names(byName));
        Assert.Equal(["Ângela Chefe", "Carla Fiscal"], Names(byRoom));
        Assert.Equal(["Bruno Volante"], Names(withoutRoom));
        Assert.Equal(["101", "201", "1010"], rooms.GetProperty("items").EnumerateArray().Select(r => r.GetProperty("room").GetString() ?? ""));
        Assert.Equal(2, rooms.GetProperty("items")[0].GetProperty("staffCount").GetInt32());
    }

    [Fact]
    public async Task Search_by_full_cpf_finds_member()
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var roleId = (await TestData.CreateRoleAsync(client)).Id();
        var cpf = TestData.NewCpf();
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Procurada", cpf, roleId });
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Outra Pessoa", cpf = TestData.NewCpf(), roleId });

        var page = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?search={Uri.EscapeDataString(TestData.Masked(cpf))}");

        Assert.Equal(["Pessoa Procurada"], Names(page));
    }

    [Fact]
    public async Task Attendance_updates_summary_and_rejects_stale_version()
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var member = await (await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Fictícia", cpf = TestData.NewCpf(), roleId = (await TestData.CreateRoleAsync(client)).Id() }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var url = $"/api/v1/events/{eventId}/staff/{member.Id()}/attendance";
        var version = member.GetProperty("version").GetGuid();

        var present = await client.PutAsJsonAsync(url, new { attendance = "Present", expectedVersion = version });
        var stale = await client.PutAsJsonAsync(url, new { attendance = "Absent", expectedVersion = version });

        Assert.Equal(HttpStatusCode.OK, present.StatusCode);
        Assert.Equal("Present", (await present.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("attendance").GetString());
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        var summary = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}");
        Assert.Equal(1, summary.GetProperty("presentCount").GetInt32());
        Assert.Equal(0, summary.GetProperty("pendingCount").GetInt32());
        var filtered = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?attendance=Present");
        Assert.Equal(1, filtered.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task Allocation_toggles_independently_of_attendance_and_updates_summary_and_filter()
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var roleId = (await TestData.CreateRoleAsync(client)).Id();
        var member = await (await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Alocada", cpf = TestData.NewCpf(), roleId }))
            .Content.ReadFromJsonAsync<JsonElement>();
        await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Não Alocada", cpf = TestData.NewCpf(), roleId });
        var url = $"/api/v1/events/{eventId}/staff/{member.Id()}/allocation";
        Assert.False(member.GetProperty("allocated").GetBoolean());

        var allocated = await client.PutAsJsonAsync(url, new { allocated = true, expectedVersion = member.GetProperty("version").GetGuid() });
        var stale = await client.PutAsJsonAsync(url, new { allocated = false, expectedVersion = member.GetProperty("version").GetGuid() });
        var missing = await client.PutAsJsonAsync(url, new { expectedVersion = Guid.Empty });

        Assert.Equal(HttpStatusCode.OK, allocated.StatusCode);
        var body = await allocated.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("allocated").GetBoolean());
        Assert.Equal("Pending", body.GetProperty("attendance").GetString());
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        var summary = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}");
        Assert.Equal(1, summary.GetProperty("allocatedCount").GetInt32());
        Assert.Equal(["Pessoa Alocada"], Names(await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?allocated=true")));
        Assert.Equal(["Pessoa Não Alocada"], Names(await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{eventId}/staff?allocated=false")));
    }

    [Fact]
    public async Task Update_changes_role_and_room_and_keeps_attendance()
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var floater = (await TestData.CreateRoleAsync(client, "Volante")).Id();
        var proctor = await TestData.CreateRoleAsync(client, "Fiscal de sala");
        var cpf = TestData.NewCpf();
        var member = await (await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Fictícia", cpf, roleId = floater }))
            .Content.ReadFromJsonAsync<JsonElement>();
        var attended = await (await client.PutAsJsonAsync($"/api/v1/events/{eventId}/staff/{member.Id()}/attendance",
            new { attendance = "Present", expectedVersion = member.GetProperty("version").GetGuid() })).Content.ReadFromJsonAsync<JsonElement>();

        var response = await client.PutAsJsonAsync($"/api/v1/events/{eventId}/staff/{member.Id()}", new
        {
            fullName = "Pessoa Fictícia",
            cpf,
            roleId = proctor.Id(),
            room = "207",
            notes = "Remanejada",
            expectedVersion = attended.GetProperty("version").GetGuid(),
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(proctor.GetProperty("name").GetString(), updated.GetProperty("roleName").GetString());
        Assert.Equal("207", updated.GetProperty("room").GetString());
        Assert.Equal("Present", updated.GetProperty("attendance").GetString());
        Assert.Equal("Remanejada", updated.GetProperty("notes").GetString());
    }

    [Fact]
    public async Task Remove_deletes_the_assignment()
    {
        using var client = fixture.Api.CreateClient();
        var eventId = (await TestData.CreateEventAsync(client)).Id();
        var member = await (await TestData.AddStaffAsync(client, eventId, new { fullName = "Pessoa Fictícia", cpf = TestData.NewCpf(), roleId = (await TestData.CreateRoleAsync(client)).Id() }))
            .Content.ReadFromJsonAsync<JsonElement>();

        var removed = await client.DeleteAsync($"/api/v1/events/{eventId}/staff/{member.Id()}");
        var again = await client.DeleteAsync($"/api/v1/events/{eventId}/staff/{member.Id()}");

        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, again.StatusCode);
    }

    private static string[] Names(JsonElement page) =>
        page.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("fullName").GetString() ?? string.Empty).ToArray();
}
