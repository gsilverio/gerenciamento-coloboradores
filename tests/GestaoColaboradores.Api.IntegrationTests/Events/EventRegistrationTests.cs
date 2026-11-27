using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace GestaoColaboradores.Api.IntegrationTests.Events;

/// <summary>Link de inscrição do evento: CPF já cadastrado, cadastro novo, encerramento e isolamento.</summary>
[Collection(ApiCollection.Name)]
public sealed class EventRegistrationTests(ApiFixture fixture)
{
    [Fact]
    public async Task Every_event_has_its_own_link_and_the_public_page_exposes_only_event_data()
    {
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var first = await NewEventAsync(client);
        var second = await NewEventAsync(client);

        var page = await anonymous.GetFromJsonAsync<JsonElement>(PublicPath(first.Code));
        var unknown = await anonymous.GetAsync(PublicPath(new string('0', 32)));
        var anonymousLink = await anonymous.GetAsync($"/api/v1/events/{first.Id}/registration");

        Assert.Equal(32, first.Code.Length);
        Assert.NotEqual(first.Code, second.Code);
        Assert.Equal(["tenantName", "tenantSlug", "eventName", "date", "location", "status"], page.EnumerateObject().Select(p => p.Name));
        Assert.Equal("Open", page.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousLink.StatusCode);
    }

    [Fact]
    public async Task Person_of_the_base_registers_with_the_cpf_only_once()
    {
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var role = await TestData.CreateRoleAsync(client);
        var evt = await NewEventAsync(client);
        var cpf = TestData.NewCpf();
        (await anonymous.PostAsJsonAsync(await fixture.SignUpPathAsync(), SignUpBody(cpf, role.Id()))).EnsureSuccessStatusCode();

        var registered = await RegisterAsync(anonymous, evt.Code, TestData.Masked(cpf));
        var repeated = await RegisterAsync(anonymous, evt.Code, cpf);

        Assert.Equal("""{"status":"Registered"}""", await registered.Content.ReadAsStringAsync());
        Assert.Equal("AlreadyRegistered", await StatusAsync(repeated));
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
        {
            var member = await dbContext.EventStaffMembers.AsNoTracking().SingleAsync(s => s.EventId == evt.Id);
            var person = await dbContext.Collaborators.AsNoTracking().SingleAsync(c => c.Cpf == Cpf.FromPersisted(cpf));
            Assert.Equal(person.Id, member.CollaboratorId);
            // Não favorito entra sem função: a de interesse só orienta a coordenação.
            Assert.Null(member.RoleId);
            Assert.False(member.IsAllocated);
            Assert.Equal(AttendanceStatus.Pending, member.Attendance);
        });
    }

    [Fact]
    public async Task Unknown_cpf_requires_the_form_which_creates_person_and_registration_together()
    {
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var evt = await NewEventAsync(client);
        var cpf = TestData.NewCpf();

        var byCpf = await RegisterAsync(anonymous, evt.Code, cpf);
        var withoutConsent = await anonymous.PostAsJsonAsync(PublicPath(evt.Code) + "/sign-up", SignUpBody(cpf, null, consent: false));
        await AssertStaffCountAsync(evt.Id, 0);
        var signUp = await anonymous.PostAsJsonAsync(PublicPath(evt.Code) + "/sign-up", SignUpBody(cpf, null));
        var again = await anonymous.PostAsJsonAsync(PublicPath(evt.Code) + "/sign-up", SignUpBody(cpf, null));
        var invalid = await RegisterAsync(anonymous, evt.Code, "111.111.111-11");

        Assert.Equal("SignUpRequired", await StatusAsync(byCpf));
        Assert.Equal(HttpStatusCode.BadRequest, withoutConsent.StatusCode);
        Assert.Equal("Registered", await StatusAsync(signUp));
        Assert.Equal("AlreadyRegistered", await StatusAsync(again));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        await AssertStaffCountAsync(evt.Id, 1);
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
        {
            var person = await dbContext.Collaborators.AsNoTracking().SingleAsync(c => c.Cpf == Cpf.FromPersisted(cpf));
            Assert.Single(await dbContext.TenantCollaborators.AsNoTracking().Where(l => l.CollaboratorId == person.Id).ToListAsync());
        });
    }

    [Fact]
    public async Task Sign_up_of_someone_already_in_the_base_only_registers_without_changing_data()
    {
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var evt = await NewEventAsync(client);
        var cpf = TestData.NewCpf();
        (await anonymous.PostAsJsonAsync(await fixture.SignUpPathAsync(), SignUpBody(cpf, null))).EnsureSuccessStatusCode();

        var signUp = await anonymous.PostAsJsonAsync(PublicPath(evt.Code) + "/sign-up", SignUpBody(cpf, null, fullName: "Nome Trocado Por Terceiro"));

        Assert.Equal("Registered", await StatusAsync(signUp));
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
        {
            Assert.Equal("Pessoa Fictícia", (await dbContext.Collaborators.AsNoTracking().SingleAsync(c => c.Cpf == Cpf.FromPersisted(cpf))).FullName);
            Assert.Equal("Pessoa Fictícia", (await dbContext.EventStaffMembers.AsNoTracking().SingleAsync(s => s.EventId == evt.Id)).FullName);
        });
    }

    [Fact]
    public async Task Pre_registered_staff_keeps_the_allocation_and_takes_the_name_of_the_completed_sign_up_in_upcoming_events()
    {
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var role = await TestData.CreateRoleAsync(client);
        var evt = await NewEventAsync(client);
        // Relógio dos testes: 15/01/2026. Evento de hoje ainda conta como próximo; o de ontem guarda o nome da época.
        var today = await NewEventAsync(client, "2026-01-15");
        var past = await NewEventAsync(client, "2026-01-15");
        var cpf = TestData.NewCpf();
        foreach (var eventId in new[] { evt.Id, today.Id, past.Id })
            (await TestData.AddStaffAsync(client, eventId,
                new { fullName = "Nome da Planilha", cpf, roleId = role.Id(), room = "101", notes = (string?)null })).EnsureSuccessStatusCode();
        (await client.PutAsJsonAsync($"/api/v1/events/{past.Id}",
            new { name = "Evento que passou", date = "2026-01-14", location = (string?)null, expectedVersion = past.Version })).EnsureSuccessStatusCode();
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
        {
            var member = await dbContext.EventStaffMembers.SingleAsync(s => s.EventId == evt.Id);
            member.RegisterAllocation(true, DateTimeOffset.UtcNow);
            await dbContext.SaveChangesAsync();
        });

        var byCpf = await RegisterAsync(anonymous, evt.Code, cpf);
        var signUp = await anonymous.PostAsJsonAsync(PublicPath(evt.Code) + "/sign-up", SignUpBody(cpf, null, fullName: "Nome  Completo   Correto"));

        Assert.Equal("SignUpRequired", await StatusAsync(byCpf));
        Assert.Equal("AlreadyRegistered", await StatusAsync(signUp));
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
        {
            var person = await dbContext.Collaborators.AsNoTracking().SingleAsync(c => c.Cpf == Cpf.FromPersisted(cpf));
            var members = await dbContext.EventStaffMembers.AsNoTracking().Where(s => s.Cpf == Cpf.FromPersisted(cpf)).ToListAsync();
            Assert.All(members, member => Assert.Equal(person.Id, member.CollaboratorId));
            var upcoming = members.Single(s => s.EventId == evt.Id);
            Assert.Equal("Nome Completo Correto", upcoming.FullName);
            Assert.Equal("101", upcoming.Room);
            Assert.Equal(role.Id(), upcoming.RoleId);
            Assert.True(upcoming.IsAllocated);
            Assert.Equal("Nome Completo Correto", members.Single(s => s.EventId == today.Id).FullName);
            Assert.Equal("Nome da Planilha", members.Single(s => s.EventId == past.Id).FullName);
            Assert.False(await dbContext.PendingCollaborators.AnyAsync(p => p.Cpf == Cpf.FromPersisted(cpf)));
        });
    }

    [Fact]
    public async Task Closed_or_past_event_refuses_registrations_and_the_toggle_checks_the_version()
    {
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var evt = await NewEventAsync(client);
        // Relógio dos testes: 15/01/2026, 12h UTC.
        var today = await NewEventAsync(client, "2026-01-15");
        var past = await NewEventAsync(client, "2026-01-15");
        (await client.PutAsJsonAsync($"/api/v1/events/{past.Id}",
            new { name = "Evento que passou", date = "2026-01-14", location = (string?)null, expectedVersion = past.Version })).EnsureSuccessStatusCode();
        var cpf = TestData.NewCpf();
        var path = $"/api/v1/events/{evt.Id}/registration";

        var closed = await client.PutAsJsonAsync(path, new { enabled = false, expectedVersion = evt.Version });
        var stale = await client.PutAsJsonAsync(path, new { enabled = true, expectedVersion = evt.Version });
        var page = await anonymous.GetFromJsonAsync<JsonElement>(PublicPath(evt.Code));
        var byCpf = await RegisterAsync(anonymous, evt.Code, cpf);
        var signUp = await anonymous.PostAsJsonAsync(PublicPath(evt.Code) + "/sign-up", SignUpBody(cpf, null));
        var onPast = await anonymous.PostAsJsonAsync(PublicPath(past.Code) + "/sign-up", SignUpBody(cpf, null));
        var onToday = await RegisterAsync(anonymous, today.Code, cpf);

        Assert.False((await closed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("isEnabled").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal("Closed", page.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, byCpf.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, signUp.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, onPast.StatusCode);
        Assert.Equal("SignUpRequired", await StatusAsync(onToday));
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
            Assert.False(await dbContext.Collaborators.AnyAsync(c => c.Cpf == Cpf.FromPersisted(cpf))));
    }

    [Fact]
    public async Task Link_is_issued_on_demand_lasts_seven_days_and_never_passes_the_event_day()
    {
        using var client = fixture.CreateClient();
        var created = await TestData.CreateEventAsync(client);
        var before = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{created.Id()}/registration");
        var renewWithoutLink = await client.PostAsJsonAsync($"/api/v1/events/{created.Id()}/registration/link",
            new { keepCode = true, expectedVersion = before.Id("version") });
        var link = await IssueAsync(client, created.Id(), before.Id("version"));
        var stale = await client.PostAsJsonAsync($"/api/v1/events/{created.Id()}/registration/link",
            new { keepCode = false, expectedVersion = before.Id("version") });
        // Relógio dos testes: 15/01/2026, 12h UTC. Evento em 17/01 termina à 0h de 18/01 em Brasília (3h UTC).
        var soon = await NewEventAsync(client, "2026-01-17");
        var soonLink = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{soon.Id}/registration");

        Assert.Equal(JsonValueKind.Null, before.GetProperty("code").ValueKind);
        Assert.Equal(HttpStatusCode.BadRequest, renewWithoutLink.StatusCode);
        Assert.Matches("^[A-Za-z0-9_-]{32}$", link.GetProperty("code").GetString()!);
        Assert.Equal(new DateTimeOffset(2026, 1, 22, 12, 0, 0, TimeSpan.Zero), link.GetProperty("expiresAt").GetDateTimeOffset());
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal(new DateTimeOffset(2026, 1, 18, 3, 0, 0, TimeSpan.Zero), soonLink.GetProperty("expiresAt").GetDateTimeOffset());
    }

    [Fact]
    public async Task Expired_link_is_refused_until_renewed_and_a_new_link_kills_the_old_one()
    {
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var evt = await NewEventAsync(client);
        var expired = new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
        await fixture.InTenantAsync(DefaultTenant.Id, dbContext =>
            dbContext.Events.Where(e => e.Id == evt.Id).ExecuteUpdateAsync(set => set.SetProperty(e => e.RegistrationExpiresAt, expired)));

        var page = await anonymous.GetFromJsonAsync<JsonElement>(PublicPath(evt.Code));
        var byCpf = await RegisterAsync(anonymous, evt.Code, TestData.NewCpf());
        var signUp = await anonymous.PostAsJsonAsync(PublicPath(evt.Code) + "/sign-up", SignUpBody(TestData.NewCpf(), null));
        await AssertStaffCountAsync(evt.Id, 0);
        var renewed = await IssueAsync(client, evt.Id, evt.Version, keepCode: true);
        var afterRenewal = await RegisterAsync(anonymous, evt.Code, TestData.NewCpf());
        var replaced = await IssueAsync(client, evt.Id, renewed.Id("version"));
        var oldLink = await anonymous.GetAsync(PublicPath(evt.Code));
        var newLink = await anonymous.GetAsync(PublicPath(replaced.GetProperty("code").GetString()!));

        Assert.Equal("Expired", page.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, byCpf.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, signUp.StatusCode);
        Assert.Equal(evt.Code, renewed.GetProperty("code").GetString());
        Assert.Equal("SignUpRequired", await StatusAsync(afterRenewal));
        Assert.Equal(HttpStatusCode.NotFound, oldLink.StatusCode);
        Assert.Equal(HttpStatusCode.OK, newLink.StatusCode);
    }

    [Fact]
    public async Task Honeypot_discards_the_submission_with_the_success_response()
    {
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var evt = await NewEventAsync(client);

        var byCpf = await anonymous.PostAsJsonAsync(PublicPath(evt.Code) + "/registrations", new { cpf = TestData.NewCpf(), website = "https://robo.test" });
        var signUp = await anonymous.PostAsJsonAsync(PublicPath(evt.Code) + "/sign-up", SignUpBody(TestData.NewCpf(), null, website: "https://robo.test"));

        Assert.Equal("Registered", await StatusAsync(byCpf));
        Assert.Equal("Registered", await StatusAsync(signUp));
        await AssertStaffCountAsync(evt.Id, 0);
    }

    [Fact]
    public async Task Link_and_base_of_another_tenant_stay_isolated()
    {
        var otherTenant = await fixture.CreateTenantAsync();
        var now = DateTimeOffset.UtcNow;
        var cpf = TestData.NewCpf();
        var otherEvent = Event.Create(otherTenant, "Evento de outra empresa", new DateOnly(2026, 12, 1), null, now).Value;
        Assert.True(otherEvent.IssueRegistrationLink(keepCode: false, new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero)).IsSuccess);
        var person = Collaborator.SignUp(otherTenant, new CollaboratorData("Pessoa de Outra Empresa", cpf, "(96) 99123-4567", null,
            "68900-000", "Rua Original", "1", null, "Centro", "Macapá", "AP", null), consentAccepted: true, now).Value;
        await fixture.InTenantAsync(otherTenant, async dbContext =>
        {
            dbContext.Events.Add(otherEvent);
            dbContext.Collaborators.Add(person);
            dbContext.TenantCollaborators.Add(TenantCollaborator.SignUp(otherTenant, person.Id, null, true, now).Value);
            await dbContext.SaveChangesAsync();
        });
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var evt = await NewEventAsync(client);

        // O código define a empresa, mesmo com sessão de outra: a inscrição cai no evento dele e nada muda aqui.
        Assert.Equal("Registered", await StatusAsync(await RegisterAsync(client, otherEvent.RegistrationCode!, cpf)));
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
            Assert.False(await dbContext.EventStaffMembers.AnyAsync(m => m.EventId == otherEvent.Id)));
        // As rotas internas respondem 404.
        Assert.Equal(HttpStatusCode.NotFound, (await client.PostAsJsonAsync($"/api/v1/events/{otherEvent.Id}/registration/link",
            new { keepCode = false, expectedVersion = otherEvent.Version })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"/api/v1/events/{otherEvent.Id}/registration")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PutAsJsonAsync($"/api/v1/events/{otherEvent.Id}/registration",
            new { enabled = false, expectedVersion = otherEvent.Version })).StatusCode);

        // Pessoa cadastrada só em outra empresa: com o aceite, entra no evento e na base desta, sem novo cadastro nem mudança de dados.
        Assert.Equal(HttpStatusCode.BadRequest, (await RegisterAsync(anonymous, evt.Code, cpf, consent: false)).StatusCode);
        await AssertStaffCountAsync(evt.Id, 0);
        var registered = await RegisterAsync(anonymous, evt.Code, cpf);
        Assert.Equal("""{"status":"Registered"}""", await registered.Content.ReadAsStringAsync());
        Assert.Equal("AlreadyRegistered", await StatusAsync(await RegisterAsync(anonymous, evt.Code, cpf)));
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
        {
            var member = await dbContext.EventStaffMembers.AsNoTracking().SingleAsync(s => s.EventId == evt.Id);
            Assert.Equal(person.Id, member.CollaboratorId);
            Assert.Equal("Pessoa de Outra Empresa", member.FullName);
            Assert.Null(member.RoleId);
            var link = await dbContext.TenantCollaborators.AsNoTracking().SingleAsync(l => l.CollaboratorId == person.Id);
            Assert.Null(link.PreferredRoleId);
            Assert.Equal(1, await dbContext.Collaborators.CountAsync(c => c.Cpf == Cpf.FromPersisted(cpf)));
        });
        await fixture.InTenantAsync(otherTenant, async dbContext =>
        {
            Assert.True((await dbContext.Events.AsNoTracking().SingleAsync(e => e.Id == otherEvent.Id)).RegistrationsEnabled);
            Assert.Equal(person.Id, (await dbContext.EventStaffMembers.SingleAsync(s => s.EventId == otherEvent.Id)).CollaboratorId);
            Assert.Equal(otherEvent.RegistrationCode, (await dbContext.Events.AsNoTracking().SingleAsync(e => e.Id == otherEvent.Id)).RegistrationCode);
            Assert.Equal("Rua Original", (await dbContext.Collaborators.AsNoTracking().SingleAsync(c => c.Id == person.Id)).Street);
        });
    }

    [Fact]
    public async Task Pending_person_registered_elsewhere_is_completed_by_the_cpf()
    {
        var otherTenant = await fixture.CreateTenantAsync();
        var cpf = TestData.NewCpf();
        var person = Collaborator.SignUp(otherTenant, new CollaboratorData("Nome do Cadastro", cpf, "(96) 99123-4567", null,
            "68900-000", "Rua Original", "1", null, "Centro", "Macapá", "AP", null), consentAccepted: true, DateTimeOffset.UtcNow).Value;
        await fixture.InTenantAsync(otherTenant, async dbContext =>
        {
            dbContext.AddRange(person, TenantCollaborator.SignUp(otherTenant, person.Id, null, true, DateTimeOffset.UtcNow).Value);
            await dbContext.SaveChangesAsync();
        });
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var evt = await NewEventAsync(client);
        (await TestData.AddStaffAsync(client, evt.Id, new { fullName = "Digitado pela Coordenação", cpf })).EnsureSuccessStatusCode();

        var outcome = await RegisterAsync(anonymous, evt.Code, cpf);

        Assert.Equal("AlreadyRegistered", await StatusAsync(outcome));
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
        {
            Assert.False(await dbContext.PendingCollaborators.AnyAsync(p => p.Cpf == Cpf.FromPersisted(cpf)));
            Assert.True(await dbContext.TenantCollaborators.AnyAsync(l => l.CollaboratorId == person.Id));
            Assert.Equal(person.Id, (await dbContext.EventStaffMembers.AsNoTracking().SingleAsync(s => s.EventId == evt.Id)).CollaboratorId);
        });
    }

    [Fact]
    public async Task Simultaneous_registrations_create_a_single_staff_member()
    {
        using var client = fixture.CreateClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var evt = await NewEventAsync(client);
        var cpf = TestData.NewCpf();

        var responses = await Task.WhenAll(Enumerable.Range(0, 4)
            .Select(_ => anonymous.PostAsJsonAsync(PublicPath(evt.Code) + "/sign-up", SignUpBody(cpf, null))));

        Assert.All(responses, r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Conflict }));
        await AssertStaffCountAsync(evt.Id, 1);
    }

    [Fact]
    public async Task Registration_has_its_own_rate_limit()
    {
        var api = await ApiFixture.StartIsolatedAsync(new Dictionary<string, string?> { ["Security:RateLimiting:PublicRegistrationPermitLimit"] = "2" });
        try
        {
            using var anonymous = api.CreateAnonymousClient();
            var statuses = new List<HttpStatusCode>();
            for (var i = 0; i < 3; i++)
                statuses.Add((await RegisterAsync(anonymous, new string('0', 32), TestData.NewCpf())).StatusCode);

            Assert.Equal([HttpStatusCode.NotFound, HttpStatusCode.NotFound, HttpStatusCode.TooManyRequests], statuses);
        }
        finally
        {
            await api.DisposeAsync();
        }
    }

    [Fact]
    public async Task Migration_gives_a_distinct_enabled_link_to_existing_events()
    {
        var api = await ApiFixture.StartIsolatedAsync(new Dictionary<string, string?>());
        try
        {
            await api.InTenantAsync(DefaultTenant.Id, async dbContext =>
            {
                dbContext.Events.Add(Event.Create(DefaultTenant.Id, "Evento antigo A", new DateOnly(2026, 12, 1), null, DateTimeOffset.UtcNow).Value);
                dbContext.Events.Add(Event.Create(DefaultTenant.Id, "Evento antigo B", new DateOnly(2026, 12, 1), null, DateTimeOffset.UtcNow).Value);
                await dbContext.SaveChangesAsync();
                var migrator = dbContext.GetService<IMigrator>();
                await migrator.MigrateAsync("AddUserTutorials");
                await migrator.MigrateAsync();
            });
            await api.InTenantAsync(DefaultTenant.Id, async dbContext =>
            {
                var events = await dbContext.Events.AsNoTracking().ToListAsync();
                Assert.Equal(2, events.Select(e => e.RegistrationCode).Distinct().Count());
                Assert.All(events, e => Assert.Matches("^[0-9a-f]{32}$", e.RegistrationCode));
                Assert.All(events, e => Assert.NotNull(e.RegistrationExpiresAt));
                Assert.All(events, e => Assert.True(e.RegistrationsEnabled));
            });
        }
        finally
        {
            await api.DisposeAsync();
        }
    }

    private sealed record NewEvent(Guid Id, string Code, Guid Version);

    private static async Task<NewEvent> NewEventAsync(HttpClient client, string date = "2026-12-05")
    {
        var created = await client.PostAsJsonAsync("/api/v1/events", new { name = "Evento com inscrição", date, location = "Local fictício" });
        created.EnsureSuccessStatusCode();
        var id = (await created.Content.ReadFromJsonAsync<JsonElement>()).Id();
        var empty = await client.GetFromJsonAsync<JsonElement>($"/api/v1/events/{id}/registration");
        var link = await IssueAsync(client, id, empty.Id("version"));
        return new NewEvent(id, link.GetProperty("code").GetString()!, link.Id("version"));
    }

    private static async Task<JsonElement> IssueAsync(HttpClient client, Guid eventId, Guid version, bool keepCode = false)
    {
        var response = await client.PostAsJsonAsync($"/api/v1/events/{eventId}/registration/link", new { keepCode, expectedVersion = version });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static string PublicPath(string code) => $"/api/v1/event-links/{code}";

    private static Task<HttpResponseMessage> RegisterAsync(HttpClient client, string code, string cpf, bool consent = true) =>
        client.PostAsJsonAsync(PublicPath(code) + "/registrations", new { cpf, consentAccepted = consent, website = "" });

    private static async Task<string?> StatusAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString();
    }

    private Task AssertStaffCountAsync(Guid eventId, int expected) =>
        fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
            Assert.Equal(expected, await dbContext.EventStaffMembers.CountAsync(s => s.EventId == eventId)));

    private static object SignUpBody(string cpf, Guid? preferredRoleId, bool consent = true, string fullName = "Pessoa Fictícia", string? website = null) => new
    {
        fullName,
        cpf,
        phone = "(96) 99999-0000",
        preferredRoleId,
        postalCode = "68900-000",
        street = "Rua Fictícia",
        number = "200",
        complement = (string?)null,
        district = "Centro",
        city = "Macapá",
        state = "AP",
        notes = (string?)null,
        consentAccepted = consent,
        website,
    };
}
