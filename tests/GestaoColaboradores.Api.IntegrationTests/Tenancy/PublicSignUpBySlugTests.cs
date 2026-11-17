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

/// <summary>"Trabalhe Conosco" por slug: o tenant vem da rota, nunca do token nem do tenant padrão.</summary>
[Collection(ApiCollection.Name)]
public sealed class PublicSignUpBySlugTests(ApiFixture fixture)
{
    [Fact]
    public async Task Sign_up_through_a_tenant_slug_lands_only_in_that_tenant()
    {
        var (tenantId, slug) = await NewTenantAsync();
        var role = StaffRole.Create(tenantId, "Função da empresa do link", null, DateTimeOffset.UtcNow).Value;
        await fixture.InTenantAsync(tenantId, async dbContext =>
        {
            dbContext.StaffRoles.Add(role);
            await dbContext.SaveChangesAsync();
        });
        using var anonymous = fixture.CreateAnonymousClient();
        var cpf = TestData.NewCpf();

        var tenant = await anonymous.GetFromJsonAsync<JsonElement>($"/api/v1/public/{slug.ToUpperInvariant()}");
        var roles = await anonymous.GetFromJsonAsync<JsonElement>($"/api/v1/public/{slug}/sign-up/roles?pageSize=100");
        var signUp = await anonymous.PostAsJsonAsync($"/api/v1/public/{slug}/collaborators/sign-up", SignUpBody(cpf, role.Id));
        var inDefault = await fixture.CreateClient().GetFromJsonAsync<JsonElement>($"/api/v1/collaborators?search={cpf}");

        Assert.Equal("Empresa do link", tenant.GetProperty("name").GetString());
        Assert.Equal(slug, tenant.GetProperty("slug").GetString());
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
    public async Task Role_of_another_tenant_is_refused_in_the_slug_sign_up()
    {
        var (_, slug) = await NewTenantAsync();
        using var admin = fixture.CreateClient();
        var defaultRole = await TestData.CreateRoleAsync(admin, "Função do tenant padrão");
        using var anonymous = fixture.CreateAnonymousClient();
        var cpf = TestData.NewCpf();

        var signUp = await anonymous.PostAsJsonAsync($"/api/v1/public/{slug}/collaborators/sign-up", SignUpBody(cpf, defaultRole.Id()));

        Assert.Equal(HttpStatusCode.BadRequest, signUp.StatusCode);
        await using var scope = fixture.Api.Services.CreateAsyncScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<AppDbContext>().Collaborators.AnyAsync(c => c.Cpf == Cpf.FromPersisted(cpf)));
    }

    [Fact]
    public async Task Unknown_or_inactive_slug_and_the_old_routes_are_not_found()
    {
        var (inactiveId, inactiveSlug) = await NewTenantAsync();
        await using (var scope = fixture.Api.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Tenants
                .Where(t => t.Id == inactiveId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(t => t.IsActive, false));
        }
        using var anonymous = fixture.CreateAnonymousClient();
        var cpf = TestData.NewCpf();

        var unknown = await anonymous.GetAsync("/api/v1/public/empresa-que-nao-existe");
        var unknownSignUp = await anonymous.PostAsJsonAsync("/api/v1/public/empresa-que-nao-existe/collaborators/sign-up", SignUpBody(cpf, null));
        var inactive = await anonymous.GetAsync($"/api/v1/public/{inactiveSlug}/sign-up/roles");
        var inactiveSignUp = await anonymous.PostAsJsonAsync($"/api/v1/public/{inactiveSlug}/collaborators/sign-up", SignUpBody(cpf, null));
        var oldSignUp = await anonymous.PostAsJsonAsync("/api/v1/collaborators/sign-up", SignUpBody(cpf, null));
        var oldRoles = await anonymous.GetAsync("/api/v1/collaborators/sign-up/roles");

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, unknownSignUp.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inactive.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, inactiveSignUp.StatusCode);
        // Rotas antigas sem slug deixaram de existir: caem no fallback protegido (401 sem login) e não gravam nada.
        Assert.False(oldSignUp.IsSuccessStatusCode);
        Assert.False(oldRoles.IsSuccessStatusCode);
        await using var check = fixture.Api.Services.CreateAsyncScope();
        Assert.False(await check.ServiceProvider.GetRequiredService<AppDbContext>().Collaborators.AnyAsync(c => c.Cpf == Cpf.FromPersisted(cpf)));
    }

    [Fact]
    public async Task Logged_in_user_of_another_tenant_signs_up_in_the_tenant_of_the_slug()
    {
        var (tenantId, slug) = await NewTenantAsync();
        using var client = fixture.CreateAnonymousClient();
        var token = await fixture.CreateReadyUserAsync(client);
        var cpf = TestData.NewCpf();

        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/public/{slug}/collaborators/sign-up")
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

    private async Task<(Guid Id, string Slug)> NewTenantAsync()
    {
        var slug = $"empresa-{Guid.CreateVersion7().ToString("N")[^10..]}";
        using var platform = fixture.CreatePlatformAdminClient();
        var created = await platform.PostAsJsonAsync("/api/v1/platform/tenants", new
        {
            name = "Empresa do link",
            slug,
            owner = new { email = TestAuth.NewEmail(), displayName = TestAuth.DisplayName, initialPassword = TestAuth.InitialPassword },
        });
        created.EnsureSuccessStatusCode();
        return ((await created.Content.ReadFromJsonAsync<JsonElement>()).Id(), slug);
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
