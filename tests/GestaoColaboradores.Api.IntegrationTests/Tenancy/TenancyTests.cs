using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Domain.Roles;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.IntegrationTests.Tenancy;

/// <summary>
/// Isolamento entre tenants. Nesta etapa toda requisição usa o tenant padrão; os dados do "outro tenant"
/// são preparados direto no banco com o contexto daquele tenant.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class TenancyTests(ApiFixture fixture)
{
    // Entidades sem filtro de tenant, por decisão (regra de arquitetura, seção 21).
    private static readonly string[] GlobalEntities =
    [
        "AppUser", "IdentityUserClaim`1", "IdentityUserLogin`1", "IdentityUserToken`1",
        nameof(Tenant), nameof(Collaborator),
    ];

    [Fact]
    public async Task Every_business_entity_is_tenant_owned_with_the_global_filter()
    {
        await fixture.InTenantAsync(DefaultTenant.Id, dbContext =>
        {
            var problems = dbContext.Model.GetEntityTypes()
                .Where(type => !GlobalEntities.Contains(type.ClrType.Name))
                .Where(type => !typeof(ITenantOwned).IsAssignableFrom(type.ClrType)
                    || type.GetDeclaredQueryFilters().All(filter => filter.Key != AppDbContext.TenantFilter))
                .Select(type => type.ClrType.Name)
                .ToList();

            Assert.Empty(problems);
            return Task.CompletedTask;
        });
    }

    [Fact]
    public async Task Event_and_role_of_another_tenant_are_invisible_and_untouchable()
    {
        var otherTenant = await fixture.CreateTenantAsync();
        var otherEvent = Event.Create(otherTenant, "Evento de outra empresa", new DateOnly(2026, 12, 1), null, DateTimeOffset.UtcNow).Value;
        var otherRole = StaffRole.Create(otherTenant, TestData.Unique("Função de outra empresa"), null, DateTimeOffset.UtcNow).Value;
        await fixture.InTenantAsync(otherTenant, async dbContext =>
        {
            dbContext.Events.Add(otherEvent);
            dbContext.StaffRoles.Add(otherRole);
            await dbContext.SaveChangesAsync();
        });
        using var client = fixture.CreateClient();

        var get = await client.GetAsync($"/api/v1/events/{otherEvent.Id}");
        var update = await client.PutAsJsonAsync($"/api/v1/events/{otherEvent.Id}",
            new { name = "Invadido", date = "2026-12-02", location = (string?)null, expectedVersion = otherEvent.Version });
        var delete = await client.DeleteAsync($"/api/v1/events/{otherEvent.Id}");
        var deleteRole = await client.DeleteAsync($"/api/v1/roles/{otherRole.Id}");
        var ownEvent = await TestData.CreateEventAsync(client);
        var staffWithForeignRole = await TestData.AddStaffAsync(client, ownEvent.Id(),
            new { fullName = "Pessoa Fictícia", cpf = TestData.NewCpf(), roleId = otherRole.Id, room = (string?)null, notes = (string?)null });
        var roles = await client.GetFromJsonAsync<JsonElement>("/api/v1/roles?pageSize=100");

        Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, delete.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteRole.StatusCode);
        Assert.False(staffWithForeignRole.IsSuccessStatusCode);
        Assert.DoesNotContain(roles.GetProperty("items").EnumerateArray(), role => role.Id() == otherRole.Id);
        await fixture.InTenantAsync(otherTenant, async dbContext =>
        {
            var stored = await dbContext.Events.AsNoTracking().SingleAsync(e => e.Id == otherEvent.Id);
            Assert.Equal("Evento de outra empresa", stored.Name);
            Assert.True(await dbContext.StaffRoles.AnyAsync(r => r.Id == otherRole.Id));
        });
    }

    [Fact]
    public async Task Saving_an_entity_of_another_tenant_is_blocked()
    {
        var otherTenant = await fixture.CreateTenantAsync();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() => fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
        {
            dbContext.Events.Add(Event.Create(otherTenant, "Gravação cruzada", new DateOnly(2026, 12, 1), null, DateTimeOffset.UtcNow).Value);
            await dbContext.SaveChangesAsync();
        }));

        Assert.Contains("fora do tenant ativo", exception.Message);
    }

    [Fact]
    public async Task Sign_up_with_cpf_of_another_tenant_links_the_shared_person_without_changing_it()
    {
        var otherTenant = await fixture.CreateTenantAsync();
        var cpf = TestData.NewCpf();
        var person = Collaborator.SignUp(otherTenant, new CollaboratorData("Nome Dado à Outra Empresa", cpf, "(96) 99123-4567", null,
            "68900-000", "Rua Original", "1", null, "Centro", "Macapá", "AP", null), consentAccepted: true, DateTimeOffset.UtcNow).Value;
        await fixture.InTenantAsync(otherTenant, async dbContext =>
        {
            dbContext.Collaborators.Add(person);
            dbContext.TenantCollaborators.Add(TenantCollaborator.SignUp(otherTenant, person.Id, null, true, DateTimeOffset.UtcNow).Value);
            await dbContext.SaveChangesAsync();
        });
        using var admin = fixture.CreateClient();
        var role = await TestData.CreateRoleAsync(admin, "Interesse local");
        using var anonymous = fixture.CreateAnonymousClient();

        var before = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/collaborators?search={cpf}");
        var linked = await anonymous.PostAsJsonAsync("/api/v1/public/coordenacao-yuri/collaborators/sign-up", SignUpBody(cpf, "Nome Diferente Enviado Aqui", role.Id()));
        var brandNew = await anonymous.PostAsJsonAsync("/api/v1/public/coordenacao-yuri/collaborators/sign-up", SignUpBody(TestData.NewCpf(), "Pessoa Nova", role.Id()));
        var repeated = await anonymous.PostAsJsonAsync("/api/v1/public/coordenacao-yuri/collaborators/sign-up", SignUpBody(cpf, "Outra Tentativa", role.Id()));
        var after = await admin.GetFromJsonAsync<JsonElement>($"/api/v1/collaborators?search={cpf}");

        Assert.Empty(before.GetProperty("items").EnumerateArray());
        Assert.Equal(brandNew.StatusCode, linked.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
        var listed = Assert.Single(after.GetProperty("items").EnumerateArray());
        Assert.Equal("Nome Dado à Outra Empresa", listed.GetProperty("fullName").GetString());
        Assert.Equal(role.Id(), listed.Id("preferredRoleId"));
        await fixture.InTenantAsync(otherTenant, async dbContext =>
        {
            var stored = await dbContext.Collaborators.AsNoTracking().SingleAsync(c => c.Cpf == Cpf.FromPersisted(cpf));
            Assert.Equal(otherTenant, stored.OwnerTenantId);
            Assert.Equal("Rua Original", stored.Street);
            var otherLink = await dbContext.TenantCollaborators.AsNoTracking().SingleAsync(l => l.CollaboratorId == person.Id);
            Assert.Null(otherLink.PreferredRoleId);
        });
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
        {
            var link = await dbContext.TenantCollaborators.AsNoTracking().SingleAsync(l => l.CollaboratorId == person.Id);
            Assert.Equal(CollaboratorLinkSource.SignUp, link.Source);
            Assert.Equal(role.Id(), link.PreferredRoleId);
        });
    }

    private static object SignUpBody(string cpf, string fullName, Guid preferredRoleId) => new
    {
        fullName,
        cpf,
        phone = "(96) 99999-0000",
        preferredRoleId,
        postalCode = "68900-000",
        street = "Rua Enviada",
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
