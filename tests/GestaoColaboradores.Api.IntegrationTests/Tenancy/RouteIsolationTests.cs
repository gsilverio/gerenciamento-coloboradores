using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.Roles;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.IntegrationTests.Tenancy;

/// <summary>
/// Varredura de isolamento (Fase 7): toda rota de negócio, chamada por um usuário do tenant padrão com ids de outro
/// tenant, responde 404 (ou não lista nada) e o banco do outro tenant fica inalterado. Complementa <see cref="TenancyTests"/>.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class RouteIsolationTests(ApiFixture fixture)
{
    [Fact]
    public async Task Event_staff_routes_of_another_tenant_are_not_found_and_change_nothing()
    {
        var other = await SeedOtherTenantAsync();
        using var client = fixture.CreateClient();
        var staffPath = $"/api/v1/events/{other.EventId}/staff";
        var memberPath = $"{staffPath}/{other.StaffId}";

        var responses = new Dictionary<string, HttpResponseMessage>
        {
            ["listar equipe"] = await client.GetAsync(staffPath),
            ["salas"] = await client.GetAsync($"{staffPath}/rooms"),
            ["exportar"] = await client.GetAsync($"{staffPath}/export"),
            ["incluir"] = await client.PostAsJsonAsync(staffPath,
                new { fullName = "Pessoa Fictícia", cpf = TestData.NewCpf(), roleId = (Guid?)null, room = (string?)null, notes = (string?)null }),
            ["vincular da base"] = await client.PostAsJsonAsync($"{staffPath}/from-collaborators",
                new { collaboratorIds = new[] { other.CollaboratorId }, roleId = (Guid?)null }),
            ["importar"] = await ImportAsync(client, other.EventId),
            ["editar"] = await client.PutAsJsonAsync(memberPath,
                new { fullName = "Invadido", cpf = other.StaffCpf, roleId = (Guid?)null, room = "Sala X", notes = (string?)null, expectedVersion = other.StaffVersion }),
            ["alocação"] = await client.PutAsJsonAsync($"{memberPath}/allocation", new { allocated = true, expectedVersion = other.StaffVersion }),
            ["presença"] = await client.PutAsJsonAsync($"{memberPath}/attendance", new { attendance = "Present", expectedVersion = other.StaffVersion }),
            ["excluir"] = await client.DeleteAsync(memberPath),
        };

        Assert.All(responses, pair => Assert.True(pair.Value.StatusCode == HttpStatusCode.NotFound, $"{pair.Key}: {pair.Value.StatusCode}"));
        await fixture.InTenantAsync(other.TenantId, async dbContext =>
        {
            var staff = await dbContext.EventStaffMembers.AsNoTracking().Where(s => s.EventId == other.EventId).ToListAsync();
            var member = Assert.Single(staff);
            Assert.Equal(other.StaffVersion, member.Version);
            Assert.Equal("Pessoa da Outra Empresa", member.FullName);
        });
    }

    [Fact]
    public async Task Lists_and_role_edit_never_reach_data_of_another_tenant()
    {
        var other = await SeedOtherTenantAsync();
        using var client = fixture.CreateClient();
        var ownEvent = await TestData.CreateEventAsync(client, "Evento próprio para isolamento");

        var events = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events?pageSize=100&search={Uri.EscapeDataString(OtherEventName)}");
        var collaborators = await client.GetFromJsonAsync<JsonElement>($"/api/v1/collaborators?search={other.CollaboratorCpf}");
        var notInForeignEvent = await client.GetAsync($"/api/v1/collaborators?notInEventId={other.EventId}");
        var ownStaff = await client.GetAsync($"/api/v1/events/{ownEvent.Id()}/staff");
        var updateRole = await client.PutAsJsonAsync($"/api/v1/roles/{other.RoleId}",
            new { name = "Invadida", description = (string?)null, expectedVersion = other.RoleVersion });
        var foreignPersonInOwnEvent = await client.PostAsJsonAsync($"/api/v1/events/{ownEvent.Id()}/staff/from-collaborators",
            new { collaboratorIds = new[] { other.CollaboratorId }, roleId = (Guid?)null });

        Assert.Empty(events.GetProperty("items").EnumerateArray());
        Assert.Empty(collaborators.GetProperty("items").EnumerateArray());
        Assert.Equal(HttpStatusCode.OK, notInForeignEvent.StatusCode);
        Assert.Equal("no-store", ownStaff.Headers.CacheControl?.ToString()); // Equipe traz CPF: nunca em cache.
        Assert.Equal(HttpStatusCode.NotFound, updateRole.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, foreignPersonInOwnEvent.StatusCode);
        await fixture.InTenantAsync(other.TenantId, async dbContext =>
        {
            var role = await dbContext.StaffRoles.AsNoTracking().SingleAsync(r => r.Id == other.RoleId);
            Assert.Equal(other.RoleVersion, role.Version);
        });
        await fixture.InTenantAsync(Infrastructure.Tenancy.DefaultTenant.Id, async dbContext =>
            Assert.False(await dbContext.EventStaffMembers.AnyAsync(s => s.EventId == ownEvent.Id())));
    }

    private const string OtherEventName = "Evento isolado de outra empresa";

    private sealed record OtherTenant(
        Guid TenantId, Guid EventId, Guid RoleId, Guid RoleVersion, Guid StaffId, string StaffCpf, Guid StaffVersion,
        Guid CollaboratorId, string CollaboratorCpf);

    /// <summary>Evento, função, alocação e pessoa da base com vínculo, todos de um tenant novo (gravados no contexto dele).</summary>
    private async Task<OtherTenant> SeedOtherTenantAsync()
    {
        var tenantId = await fixture.CreateTenantAsync();
        var now = DateTimeOffset.UtcNow;
        var role = StaffRole.Create(tenantId, TestData.Unique("Função isolada"), null, now).Value;
        var evt = Event.Create(tenantId, OtherEventName, new DateOnly(2026, 12, 5), "Local isolado", now).Value;
        var staffCpf = TestData.NewCpf();
        var staff = EventStaffMember.Create(tenantId, evt.Id, new StaffAssignmentData("Pessoa da Outra Empresa", staffCpf, role.Id, "Sala 1", null), now).Value;
        var personCpf = TestData.NewCpf();
        var person = Collaborator.SignUp(tenantId, new CollaboratorData("Pessoa da Base Isolada", personCpf, "(96) 99123-4567", null,
            "68900-000", "Rua Isolada", "1", null, "Centro", "Macapá", "AP", null), consentAccepted: true, now).Value;
        await fixture.InTenantAsync(tenantId, async dbContext =>
        {
            dbContext.StaffRoles.Add(role);
            dbContext.Events.Add(evt);
            dbContext.EventStaffMembers.Add(staff);
            dbContext.Collaborators.Add(person);
            dbContext.TenantCollaborators.Add(TenantCollaborator.SignUp(tenantId, person.Id, null, true, now).Value);
            await dbContext.SaveChangesAsync();
        });
        return new OtherTenant(tenantId, evt.Id, role.Id, role.Version, staff.Id, staffCpf, staff.Version, person.Id, personCpf);
    }

    private static async Task<HttpResponseMessage> ImportAsync(HttpClient client, Guid eventId)
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(Encoding.UTF8.GetBytes($"Nome;CPF\r\nPessoa Importada;{TestData.NewCpf()}\r\n"));
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        form.Add(file, "file", "lista.csv");
        return await client.PostAsync($"/api/v1/events/{eventId}/staff/import", form);
    }
}
