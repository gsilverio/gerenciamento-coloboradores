using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Domain.Roles;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GestaoColaboradores.Api.IntegrationTests.Tenancy;

/// <summary>
/// Link do cadastro público na base ("Trabalhe Conosco"): o tenant vem do código opaco do link, nunca do token, do slug nem do
/// tenant padrão; a coordenação gera, renova ou troca o link, que vale 7 dias.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class PublicSignUpLinkTests(ApiFixture fixture)
{
    private const string LinkPath = "/api/v1/collaborators/sign-up-link";

    [Fact]
    public async Task Sign_up_through_a_tenant_link_lands_only_in_that_tenant()
    {
        var tenantId = await NewTenantAsync();
        var role = StaffRole.Create(tenantId, "Função da empresa do link", null, DateTimeOffset.UtcNow).Value;
        await fixture.InTenantAsync(tenantId, async dbContext =>
        {
            dbContext.StaffRoles.Add(role);
            await dbContext.SaveChangesAsync();
        });
        var code = await fixture.IssueSignUpLinkAsync(tenantId);
        using var anonymous = fixture.CreateAnonymousClient();
        var cpf = TestData.NewCpf();

        var page = await anonymous.GetFromJsonAsync<JsonElement>($"/api/v1/sign-up-links/{code}");
        var roles = await anonymous.GetFromJsonAsync<JsonElement>($"/api/v1/sign-up-links/{code}/roles?pageSize=100");
        var signUp = await anonymous.PostAsJsonAsync($"/api/v1/sign-up-links/{code}/collaborators", SignUpBody(cpf, role.Id));
        var inDefault = await fixture.CreateClient().GetFromJsonAsync<JsonElement>($"/api/v1/collaborators?search={cpf}");

        Assert.Equal(["tenantName", "status"], page.EnumerateObject().Select(p => p.Name));
        Assert.Equal("Empresa do link", page.GetProperty("tenantName").GetString());
        Assert.Equal("Open", page.GetProperty("status").GetString());
        Assert.Equal(12, roles.GetProperty("totalCount").GetInt32()); // Catálogo copiado na criação + a função criada.
        Assert.Contains(roles.GetProperty("items").EnumerateArray(), r => r.Id() == role.Id);
        Assert.Equal(HttpStatusCode.NoContent, signUp.StatusCode);
        Assert.Empty(inDefault.GetProperty("items").EnumerateArray());
        await fixture.InTenantAsync(tenantId, async dbContext =>
        {
            var person = await dbContext.Collaborators.AsNoTracking().SingleAsync(c => c.Cpf == Cpf.FromPersisted(cpf));
            Assert.Equal(tenantId, person.OwnerTenantId);
            var link = await dbContext.TenantCollaborators.AsNoTracking().SingleAsync(l => l.CollaboratorId == person.Id);
            Assert.Equal(role.Id, link.PreferredRoleId);
            Assert.Equal(CollaboratorLinkSource.SignUp, link.Source);
        });
    }

    [Fact]
    public async Task Coordination_issues_renews_and_replaces_the_link_checking_the_version()
    {
        var tenantId = await NewTenantAsync();
        using var client = fixture.CreateAnonymousClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await fixture.CreateReadyUserAsync(client, tenantId, "Member"));
        using var anonymous = fixture.CreateAnonymousClient();

        var before = await client.GetFromJsonAsync<JsonElement>(LinkPath);
        var renewWithoutLink = await client.PostAsJsonAsync(LinkPath, new { keepCode = true, expectedVersion = (Guid?)null });
        var issued = await ReadAsync(await client.PostAsJsonAsync(LinkPath, new { keepCode = false, expectedVersion = (Guid?)null }));
        var secondFirstIssue = await client.PostAsJsonAsync(LinkPath, new { keepCode = false, expectedVersion = (Guid?)null });
        var renewed = await ReadAsync(await client.PostAsJsonAsync(LinkPath, new { keepCode = true, expectedVersion = issued.Id("version") }));
        var stale = await client.PostAsJsonAsync(LinkPath, new { keepCode = false, expectedVersion = issued.Id("version") });
        var replaced = await ReadAsync(await client.PostAsJsonAsync(LinkPath, new { keepCode = false, expectedVersion = renewed.Id("version") }));
        var oldCode = await anonymous.GetAsync($"/api/v1/sign-up-links/{issued.GetProperty("code").GetString()}");
        var newCode = await anonymous.GetAsync($"/api/v1/sign-up-links/{replaced.GetProperty("code").GetString()}");

        Assert.Equal(JsonValueKind.Null, before.GetProperty("code").ValueKind);
        Assert.Equal(HttpStatusCode.BadRequest, renewWithoutLink.StatusCode);
        Assert.Matches("^[A-Za-z0-9_-]{32}$", issued.GetProperty("code").GetString()!);
        // Relógio dos testes: 15/01/2026, 12h UTC; o link vale 7 dias.
        Assert.Equal(new DateTimeOffset(2026, 1, 22, 12, 0, 0, TimeSpan.Zero), issued.GetProperty("expiresAt").GetDateTimeOffset());
        Assert.Equal(HttpStatusCode.Conflict, secondFirstIssue.StatusCode);
        Assert.Equal(issued.GetProperty("code").GetString(), renewed.GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.NotEqual(issued.GetProperty("code").GetString(), replaced.GetProperty("code").GetString());
        Assert.Equal(HttpStatusCode.NotFound, oldCode.StatusCode);
        Assert.Equal(HttpStatusCode.OK, newCode.StatusCode);
        await fixture.InTenantAsync(tenantId, async dbContext => Assert.Equal(1, await dbContext.SignUpLinks.CountAsync()));
    }

    [Fact]
    public async Task Expired_link_shows_the_status_and_refuses_the_sign_up()
    {
        var tenantId = await NewTenantAsync();
        var code = await fixture.IssueSignUpLinkAsync(tenantId);
        await fixture.InTenantAsync(tenantId, dbContext => dbContext.SignUpLinks
            .ExecuteUpdateAsync(set => set.SetProperty(l => l.ExpiresAt, new DateTimeOffset(2026, 1, 15, 12, 0, 0, TimeSpan.Zero))));
        using var anonymous = fixture.CreateAnonymousClient();
        var cpf = TestData.NewCpf();

        var page = await anonymous.GetFromJsonAsync<JsonElement>($"/api/v1/sign-up-links/{code}");
        var signUp = await anonymous.PostAsJsonAsync($"/api/v1/sign-up-links/{code}/collaborators", SignUpBody(cpf, null));

        Assert.Equal("Expired", page.GetProperty("status").GetString());
        Assert.Equal(HttpStatusCode.Conflict, signUp.StatusCode);
        await AssertNotSavedAsync(cpf);
    }

    [Fact]
    public async Task Role_of_another_tenant_is_refused_in_the_link_sign_up()
    {
        var code = await fixture.IssueSignUpLinkAsync(await NewTenantAsync());
        using var admin = fixture.CreateClient();
        var defaultRole = await TestData.CreateRoleAsync(admin, "Função do tenant padrão");
        using var anonymous = fixture.CreateAnonymousClient();
        var cpf = TestData.NewCpf();

        var signUp = await anonymous.PostAsJsonAsync($"/api/v1/sign-up-links/{code}/collaborators", SignUpBody(cpf, defaultRole.Id()));

        Assert.Equal(HttpStatusCode.BadRequest, signUp.StatusCode);
        await AssertNotSavedAsync(cpf);
    }

    [Fact]
    public async Task Unknown_code_inactive_tenant_and_the_old_slug_routes_are_not_found()
    {
        var inactiveId = await NewTenantAsync();
        var inactiveCode = await fixture.IssueSignUpLinkAsync(inactiveId);
        await using (var scope = fixture.Api.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Tenants
                .Where(t => t.Id == inactiveId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.IsActive, false));
        }
        using var anonymous = fixture.CreateAnonymousClient();
        var cpf = TestData.NewCpf();
        var unknownCode = new string('A', 32);

        var unknown = await anonymous.GetAsync($"/api/v1/sign-up-links/{unknownCode}");
        var unknownSignUp = await anonymous.PostAsJsonAsync($"/api/v1/sign-up-links/{unknownCode}/collaborators", SignUpBody(cpf, null));
        var inactive = await anonymous.GetAsync($"/api/v1/sign-up-links/{inactiveCode}/roles");
        var inactiveSignUp = await anonymous.PostAsJsonAsync($"/api/v1/sign-up-links/{inactiveCode}/collaborators", SignUpBody(cpf, null));
        var oldPage = await anonymous.GetAsync($"/api/v1/public/{DefaultTenant.Slug}");
        var oldSignUp = await anonymous.PostAsJsonAsync($"/api/v1/public/{DefaultTenant.Slug}/collaborators/sign-up", SignUpBody(cpf, null));
        var oldRoles = await anonymous.GetAsync($"/api/v1/public/{DefaultTenant.Slug}/sign-up/roles");

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownSignUp.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inactive.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inactiveSignUp.StatusCode);
        // O endereço pelo slug deixou de existir: cai no fallback protegido e não grava nada.
        Assert.False(oldPage.IsSuccessStatusCode);
        Assert.False(oldSignUp.IsSuccessStatusCode);
        Assert.False(oldRoles.IsSuccessStatusCode);
        await AssertNotSavedAsync(cpf);
    }

    [Fact]
    public async Task Logged_in_user_of_another_tenant_signs_up_in_the_tenant_of_the_link()
    {
        var tenantId = await NewTenantAsync();
        var code = await fixture.IssueSignUpLinkAsync(tenantId);
        using var client = fixture.CreateAnonymousClient();
        var token = await fixture.CreateReadyUserAsync(client);
        var cpf = TestData.NewCpf();

        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/sign-up-links/{code}/collaborators")
        {
            Content = JsonContent.Create(SignUpBody(cpf, null)),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var signUp = await client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, signUp.StatusCode);
        await fixture.InTenantAsync(tenantId, async dbContext =>
            Assert.Equal(tenantId, (await dbContext.Collaborators.AsNoTracking().SingleAsync(c => c.Cpf == Cpf.FromPersisted(cpf))).OwnerTenantId));
        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
            Assert.False(await dbContext.TenantCollaborators.AnyAsync(l =>
                dbContext.Collaborators.Any(c => c.Id == l.CollaboratorId && c.Cpf == Cpf.FromPersisted(cpf)))));
    }

    [Fact]
    public async Task Link_of_another_tenant_is_not_visible_to_the_coordination()
    {
        var otherCode = await fixture.IssueSignUpLinkAsync(await NewTenantAsync());
        using var client = fixture.CreateClient();

        var own = await client.GetFromJsonAsync<JsonElement>(LinkPath);

        Assert.NotEqual(otherCode, own.GetProperty("code").ValueKind == JsonValueKind.String ? own.GetProperty("code").GetString() : null);
    }

    private async Task AssertNotSavedAsync(string cpf)
    {
        await using var scope = fixture.Api.Services.CreateAsyncScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<AppDbContext>().Collaborators.AnyAsync(c => c.Cpf == Cpf.FromPersisted(cpf)));
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<Guid> NewTenantAsync()
    {
        using var platform = fixture.CreatePlatformAdminClient();
        var created = await platform.PostAsJsonAsync("/api/v1/platform/tenants", new
        {
            name = "Empresa do link",
            slug = $"empresa-{Guid.CreateVersion7().ToString("N")[^10..]}",
            owner = new { email = TestAuth.NewEmail(), displayName = TestAuth.DisplayName, initialPassword = TestAuth.InitialPassword },
        });
        created.EnsureSuccessStatusCode();
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).Id();
    }

    private static object SignUpBody(string cpf, Guid? preferredRoleId) => new
    {
        fullName = "Pessoa do Link Fictícia",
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
