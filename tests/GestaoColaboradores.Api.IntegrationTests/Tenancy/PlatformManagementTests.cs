using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GestaoColaboradores.Api.IntegrationTests.Tenancy;

/// <summary>Gestão pela plataforma: empresas, usuários globais, senhas e vínculos em qualquer empresa.</summary>
[Collection(ApiCollection.Name)]
public sealed class PlatformManagementTests(ApiFixture fixture)
{
    private const string TemporaryPassword = "provisoria plataforma 2026";

    [Fact]
    public async Task Platform_renames_and_deactivates_a_tenant_blocking_access_and_public_sign_up()
    {
        var (tenantId, slug, _) = await NewTenantAsync();
        using var ownerClient = fixture.CreateAnonymousClient();
        var ownerToken = await fixture.CreateReadyUserAsync(ownerClient, tenantId, "Admin");
        using var platform = fixture.CreatePlatformAdminClient();
        using var anonymous = fixture.CreateAnonymousClient();
        var listed = await FindTenantAsync(platform, slug);
        var code = await fixture.IssueSignUpLinkAsync(tenantId);

        var renamed = await platform.PutAsJsonAsync($"/api/v1/platform/tenants/{tenantId}",
            new { name = "Empresa Renomeada", isActive = false, expectedVersion = listed.Id("version") });
        var renamedBody = await renamed.Content.ReadFromJsonAsync<JsonElement>();
        var stale = await platform.PutAsJsonAsync($"/api/v1/platform/tenants/{tenantId}",
            new { name = "Outro Nome", isActive = true, expectedVersion = listed.Id("version") });
        var business = await SendAsync(ownerClient, HttpMethod.Get, "/api/v1/events", ownerToken);
        var publicPage = await anonymous.GetAsync($"/api/v1/sign-up-links/{code}");
        var reactivated = await platform.PutAsJsonAsync($"/api/v1/platform/tenants/{tenantId}",
            new { name = "Empresa Renomeada", isActive = true, expectedVersion = renamedBody.Id("version") });
        var publicAgain = await anonymous.GetFromJsonAsync<JsonElement>($"/api/v1/sign-up-links/{code}");
        var byTenantUser = await SendAsync(ownerClient, HttpMethod.Put, $"/api/v1/platform/tenants/{tenantId}", ownerToken,
            new { name = "Invasão", isActive = true, expectedVersion = renamedBody.Id("version") });

        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        Assert.Equal("Empresa Renomeada", renamedBody.GetProperty("name").GetString());
        Assert.Equal(slug, renamedBody.GetProperty("slug").GetString());
        Assert.False(renamedBody.GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, business.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, publicPage.StatusCode);
        Assert.Equal(HttpStatusCode.OK, reactivated.StatusCode);
        Assert.Equal("Empresa Renomeada", publicAgain.GetProperty("tenantName").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, byTenantUser.StatusCode);
    }

    [Fact]
    public async Task Platform_lists_users_with_memberships_of_every_tenant()
    {
        var (tenantId, _, _) = await NewTenantAsync();
        using var client = fixture.CreateAnonymousClient();
        var (email, _) = await fixture.CreatePendingUserAsync(client, tenantId, "Member");
        await AddToTenantAsync(DefaultTenantId, email, "Admin");
        using var platform = fixture.CreatePlatformAdminClient();
        using var tenantOwner = fixture.CreateClient();

        var user = await FindUserAsync(platform, email);
        var byOwner = await tenantOwner.GetAsync("/api/v1/platform/users");

        var memberships = user.GetProperty("memberships").EnumerateArray().ToList();
        Assert.Equal(2, memberships.Count);
        Assert.Contains(memberships, m => m.Id("tenantId") == tenantId && m.GetProperty("role").GetString() == "Member");
        Assert.Contains(memberships, m => m.Id("tenantId") == DefaultTenantId && m.GetProperty("role").GetString() == "Admin");
        Assert.True(user.GetProperty("mustChangePassword").GetBoolean());
        Assert.False(user.GetProperty("isPlatformAdmin").GetBoolean());
        Assert.Equal(HttpStatusCode.Forbidden, byOwner.StatusCode);
    }

    [Fact]
    public async Task Platform_deactivates_and_renames_users_but_never_leaves_a_tenant_without_owner()
    {
        var (tenantId, _, ownerEmail) = await NewTenantAsync();
        using var memberClient = fixture.CreateAnonymousClient();
        var memberToken = await fixture.CreateReadyUserAsync(memberClient, tenantId, "Member");
        using var platform = fixture.CreatePlatformAdminClient();
        var member = await FindUserByTokenAsync(platform, memberClient, memberToken);
        var soleOwner = await FindUserAsync(platform, ownerEmail);

        var deactivated = await UpdateUserAsync(platform, member, "Nome Novo Pela Plataforma", isActive: false, isPlatformAdmin: false);
        var memberAfter = await SendAsync(memberClient, HttpMethod.Get, "/api/v1/auth/me", memberToken);
        var refresh = await memberClient.PostAsync("/api/v1/auth/refresh", null);
        var ownerRefused = await UpdateUserAsync(platform, soleOwner, soleOwner.GetProperty("displayName").GetString()!, isActive: false, isPlatformAdmin: false);
        var self = await FindUserByTokenAsync(platform, platform, null);
        var selfDemote = await UpdateUserAsync(platform, self, self.GetProperty("displayName").GetString()!, isActive: true, isPlatformAdmin: false);
        var stale = await UpdateUserAsync(platform, member, "Outro", isActive: true, isPlatformAdmin: false);

        Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
        var body = await deactivated.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Nome Novo Pela Plataforma", body.GetProperty("displayName").GetString());
        Assert.False(body.GetProperty("isActive").GetBoolean());
        Assert.Equal(HttpStatusCode.Unauthorized, memberAfter.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, ownerRefused.StatusCode);
        Assert.Contains("Empresa de plataforma", (await ownerRefused.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, selfDemote.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        await using var scope = fixture.Api.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<AppDbContext>().Users.AsNoTracking();
        Assert.True((await users.SingleAsync(u => u.Id == soleOwner.Id("id"))).IsActive);
        Assert.True((await users.SingleAsync(u => u.Id == self.Id("id"))).IsPlatformAdmin);
    }

    [Fact]
    public async Task Platform_resets_password_of_a_user_of_several_tenants()
    {
        var (tenantId, _, _) = await NewTenantAsync();
        using var client = fixture.CreateAnonymousClient();
        var token = await fixture.CreateReadyUserAsync(client, tenantId, "Member");
        using var platform = fixture.CreatePlatformAdminClient();
        var user = await FindUserByTokenAsync(platform, client, token);
        await AddToTenantAsync(DefaultTenantId, user.GetProperty("email").GetString()!, "Member");
        var self = await FindUserByTokenAsync(platform, platform, null);

        var reset = await platform.PostAsJsonAsync($"/api/v1/platform/users/{user.Id()}/password-reset", new { temporaryPassword = TemporaryPassword });
        var ownReset = await platform.PostAsJsonAsync($"/api/v1/platform/users/{self.Id()}/password-reset", new { temporaryPassword = TemporaryPassword });
        using var anonymous = fixture.CreateAnonymousClient();
        var oldLogin = await TestAuth.LoginAsync(anonymous, user.GetProperty("email").GetString()!, TestAuth.ChosenPassword);
        var newLogin = await TestAuth.LoginAsync(anonymous, user.GetProperty("email").GetString()!, TemporaryPassword);
        var after = await FindUserAsync(platform, user.GetProperty("email").GetString()!);

        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, ownReset.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
        Assert.True(after.GetProperty("mustChangePassword").GetBoolean());
    }

    [Fact]
    public async Task Platform_promotes_a_new_owner_in_any_tenant_respecting_the_last_owner()
    {
        var (tenantId, _, ownerEmail) = await NewTenantAsync();
        using var client = fixture.CreateAnonymousClient();
        var (email, _) = await fixture.CreatePendingUserAsync(client, tenantId, "Member");
        using var platform = fixture.CreatePlatformAdminClient();
        var owner = await FindUserAsync(platform, ownerEmail);
        var ownerLink = MembershipIn(owner, tenantId);

        var demoteLast = await UpdateMembershipAsync(platform, tenantId, ownerLink, "Admin", isActive: true);
        var promoted = await UpdateMembershipAsync(platform, tenantId, MembershipIn(await FindUserAsync(platform, email), tenantId), "Owner", isActive: true);
        var demoteFormer = await UpdateMembershipAsync(platform, tenantId, ownerLink, "Admin", isActive: true);
        var wrongTenant = await UpdateMembershipAsync(platform, DefaultTenantId, ownerLink, "Admin", isActive: true);

        Assert.Equal(HttpStatusCode.Conflict, demoteLast.StatusCode);
        Assert.Equal(HttpStatusCode.OK, promoted.StatusCode);
        Assert.Equal("Owner", (await promoted.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("role").GetString());
        Assert.Equal(HttpStatusCode.OK, demoteFormer.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, wrongTenant.StatusCode);
        await fixture.InTenantAsync(tenantId, async dbContext =>
        {
            var newOwner = Assert.Single(await dbContext.TenantMemberships.AsNoTracking().Where(m => m.IsActive && m.Role == TenantRole.Owner).ToListAsync());
            Assert.NotEqual(owner.Id("id"), newOwner.UserId);
        });
    }

    private static readonly Guid DefaultTenantId = Infrastructure.Tenancy.DefaultTenant.Id;

    private async Task<(Guid Id, string Slug, string OwnerEmail)> NewTenantAsync()
    {
        var slug = $"empresa-{Guid.CreateVersion7().ToString("N")[^10..]}";
        var ownerEmail = TestAuth.NewEmail();
        using var platform = fixture.CreatePlatformAdminClient();
        var created = await platform.PostAsJsonAsync("/api/v1/platform/tenants", new
        {
            name = "Empresa de plataforma",
            slug,
            owner = new { email = ownerEmail, displayName = TestAuth.DisplayName, initialPassword = TestAuth.InitialPassword },
        });
        created.EnsureSuccessStatusCode();
        return ((await created.Content.ReadFromJsonAsync<JsonElement>()).Id(), slug, ownerEmail);
    }

    private async Task AddToTenantAsync(Guid tenantId, string email, string role)
    {
        using var platform = fixture.CreatePlatformAdminClient();
        (await platform.PostAsJsonAsync($"/api/v1/platform/tenants/{tenantId}/members",
            new { email, displayName = TestAuth.DisplayName, initialPassword = TestAuth.InitialPassword, role })).EnsureSuccessStatusCode();
    }

    private static async Task<JsonElement> FindTenantAsync(HttpClient platform, string slug) =>
        Assert.Single((await platform.GetFromJsonAsync<JsonElement>($"/api/v1/platform/tenants?search={slug}")).GetProperty("items").EnumerateArray());

    private static async Task<JsonElement> FindUserAsync(HttpClient platform, string email) =>
        Assert.Single((await platform.GetFromJsonAsync<JsonElement>($"/api/v1/platform/users?search={Uri.EscapeDataString(email)}"))
            .GetProperty("items").EnumerateArray());

    /// <summary>Usuário dono do token (ou do cliente, sem token explícito), achado pelo e-mail de <c>/auth/me</c>.</summary>
    private static async Task<JsonElement> FindUserByTokenAsync(HttpClient platform, HttpClient client, string? token)
    {
        var me = await SendAsync(client, HttpMethod.Get, "/api/v1/auth/me", token);
        me.EnsureSuccessStatusCode();
        return await FindUserAsync(platform, (await me.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("email").GetString()!);
    }

    private static JsonElement MembershipIn(JsonElement user, Guid tenantId) =>
        Assert.Single(user.GetProperty("memberships").EnumerateArray(), m => m.Id("tenantId") == tenantId);

    private static Task<HttpResponseMessage> UpdateUserAsync(HttpClient platform, JsonElement user, string displayName, bool isActive, bool isPlatformAdmin) =>
        platform.PutAsJsonAsync($"/api/v1/platform/users/{user.Id()}",
            new { displayName, isActive, isPlatformAdmin, expectedVersion = user.GetProperty("version").GetString() });

    private static Task<HttpResponseMessage> UpdateMembershipAsync(HttpClient platform, Guid tenantId, JsonElement membership, string role, bool isActive) =>
        platform.PutAsJsonAsync($"/api/v1/platform/tenants/{tenantId}/members/{membership.Id("membershipId")}",
            new { role, isActive, expectedVersion = membership.Id("version") });

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string? accessToken, object? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        if (accessToken is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return client.SendAsync(request);
    }
}
