using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.IntegrationTests.Tenancy;

/// <summary>Criação de empresas pela plataforma e inclusão de usuários conforme o papel.</summary>
[Collection(ApiCollection.Name)]
public sealed class TenantManagementTests(ApiFixture fixture)
{
    [Fact]
    public async Task Platform_admin_creates_tenant_with_catalog_and_first_owner()
    {
        using var platform = fixture.CreatePlatformAdminClient();
        var slug = NewSlug();
        var ownerEmail = TestAuth.NewEmail();

        var created = await platform.PostAsJsonAsync("/api/v1/platform/tenants", TenantBody("Empresa Nova", slug, ownerEmail));
        var tenant = await created.Content.ReadFromJsonAsync<JsonElement>();
        using var owner = fixture.CreateAnonymousClient();
        var login = await (await TestAuth.LoginAsync(owner, ownerEmail, TestAuth.InitialPassword)).Content.ReadFromJsonAsync<JsonElement>();
        var ownerToken = await TestAuth.ReadAccessTokenAsync(await TestAuth.ChangePasswordAsync(
            owner, login.GetProperty("accessToken").GetString()!, TestAuth.InitialPassword, TestAuth.ChosenPassword));
        var roles = await GetAsync(owner, "/api/v1/roles?pageSize=100", ownerToken);
        var defaultRoles = await fixture.CreateClient().GetFromJsonAsync<JsonElement>("/api/v1/roles?search=Chefe de sala");
        var listed = await platform.GetFromJsonAsync<JsonElement>($"/api/v1/platform/tenants?search={slug}");

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(slug, tenant.GetProperty("slug").GetString());
        Assert.Equal(tenant.Id(), login.Id("tenantId"));
        Assert.Equal("Owner", login.GetProperty("tenantRole").GetString());
        Assert.Equal(11, roles.GetProperty("totalCount").GetInt32());
        var copiedChief = Assert.Single(roles.GetProperty("items").EnumerateArray(), r => r.GetProperty("name").GetString() == "Chefe de sala");
        Assert.NotEqual(defaultRoles.GetProperty("items")[0].Id(), copiedChief.Id());
        Assert.Equal(1, Assert.Single(listed.GetProperty("items").EnumerateArray()).GetProperty("memberCount").GetInt32());
    }

    [Fact]
    public async Task Tenant_creation_rejects_duplicate_or_invalid_slug_and_non_platform_users()
    {
        using var platform = fixture.CreatePlatformAdminClient();
        var slug = NewSlug();
        (await platform.PostAsJsonAsync("/api/v1/platform/tenants", TenantBody("Primeira", slug, TestAuth.NewEmail()))).EnsureSuccessStatusCode();
        using var tenantOwner = fixture.CreateClient();

        var duplicate = await platform.PostAsJsonAsync("/api/v1/platform/tenants", TenantBody("Segunda", slug, TestAuth.NewEmail()));
        var invalid = await platform.PostAsJsonAsync("/api/v1/platform/tenants", TenantBody("Terceira", "Slug Inválido", TestAuth.NewEmail()));
        var byOwner = await tenantOwner.PostAsJsonAsync("/api/v1/platform/tenants", TenantBody("Quarta", NewSlug(), TestAuth.NewEmail()));
        var listByOwner = await tenantOwner.GetAsync("/api/v1/platform/tenants");

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, byOwner.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, listByOwner.StatusCode);
    }

    [Fact]
    public async Task Existing_user_becomes_owner_of_new_tenant_keeping_password()
    {
        using var client = fixture.CreateAnonymousClient();
        var (email, _) = await fixture.CreatePendingUserAsync(client);
        using var platform = fixture.CreatePlatformAdminClient();

        var created = await platform.PostAsJsonAsync("/api/v1/platform/tenants",
            new { name = "Outra Empresa", slug = NewSlug(), owner = new { email, displayName = "Nome Ignorado", initialPassword = "outra senha qualquer 99" } });
        var login = await TestAuth.LoginAsync(client, email, TestAuth.InitialPassword);
        var me = await GetAsync(client, "/api/v1/auth/me", await TestAuth.ReadAccessTokenAsync(login));

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        Assert.Equal(TestAuth.DisplayName, me.GetProperty("displayName").GetString());
        Assert.Equal(2, me.GetProperty("tenants").GetArrayLength());
    }

    [Fact]
    public async Task Owner_adds_admin_and_admin_adds_only_members_of_the_active_tenant()
    {
        using var ownerClient = fixture.CreateAnonymousClient();
        var otherTenant = await CreateTenantAsync();
        var ownerToken = await fixture.CreateReadyUserAsync(ownerClient, otherTenant);
        var adminEmail = TestAuth.NewEmail();

        var addAdmin = await SendAsync(ownerClient, HttpMethod.Post, "/api/v1/tenant/members", ownerToken, MemberBody(adminEmail, "Admin"));
        using var adminClient = fixture.CreateAnonymousClient();
        var adminPending = await TestAuth.ReadAccessTokenAsync(await TestAuth.LoginAsync(adminClient, adminEmail, TestAuth.InitialPassword));
        var adminToken = await TestAuth.ReadAccessTokenAsync(
            await TestAuth.ChangePasswordAsync(adminClient, adminPending, TestAuth.InitialPassword, TestAuth.ChosenPassword));
        var memberEmail = TestAuth.NewEmail();
        var addMember = await SendAsync(adminClient, HttpMethod.Post, "/api/v1/tenant/members", adminToken, MemberBody(memberEmail, "Member"));
        var addAnotherAdmin = await SendAsync(adminClient, HttpMethod.Post, "/api/v1/tenant/members", adminToken, MemberBody(TestAuth.NewEmail(), "Admin"));
        var repeated = await SendAsync(adminClient, HttpMethod.Post, "/api/v1/tenant/members", adminToken, MemberBody(memberEmail, "Member"));
        using var memberClient = fixture.CreateAnonymousClient();
        var memberToken = await TestAuth.ReadAccessTokenAsync(await TestAuth.LoginAsync(memberClient, memberEmail, TestAuth.InitialPassword));
        var memberChanged = await TestAuth.ReadAccessTokenAsync(
            await TestAuth.ChangePasswordAsync(memberClient, memberToken, TestAuth.InitialPassword, TestAuth.ChosenPassword));
        var memberList = await SendAsync(memberClient, HttpMethod.Get, "/api/v1/tenant/members", memberChanged);
        var members = await GetAsync(adminClient, "/api/v1/tenant/members?pageSize=100", adminToken);
        var defaultMembers = await fixture.CreateClient().GetFromJsonAsync<JsonElement>($"/api/v1/tenant/members?search={memberEmail}");

        Assert.Equal(HttpStatusCode.Created, addAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.Created, addMember.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, addAnotherAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, memberList.StatusCode);
        Assert.Equal(4, members.GetProperty("totalCount").GetInt32()); // Owner da criação, Owner do teste, Admin e Member.
        Assert.Contains(members.GetProperty("items").EnumerateArray(),
            m => m.GetProperty("email").GetString() == memberEmail && m.GetProperty("role").GetString() == "Member");
        Assert.Equal(0, defaultMembers.GetProperty("totalCount").GetInt32());
    }

    private async Task<Guid> CreateTenantAsync()
    {
        using var platform = fixture.CreatePlatformAdminClient();
        var created = await platform.PostAsJsonAsync("/api/v1/platform/tenants", TenantBody("Empresa de teste", NewSlug(), TestAuth.NewEmail()));
        created.EnsureSuccessStatusCode();
        return (await created.Content.ReadFromJsonAsync<JsonElement>()).Id();
    }

    private static string NewSlug() => $"empresa-{Guid.CreateVersion7().ToString("N")[^10..]}";

    private static object TenantBody(string name, string slug, string ownerEmail) => new
    {
        name,
        slug,
        owner = new { email = ownerEmail, displayName = TestAuth.DisplayName, initialPassword = TestAuth.InitialPassword },
    };

    private static object MemberBody(string email, string role) =>
        new { email, displayName = TestAuth.DisplayName, initialPassword = TestAuth.InitialPassword, role };

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string accessToken, object? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return client.SendAsync(request);
    }

    private static async Task<JsonElement> GetAsync(HttpClient client, string path, string accessToken)
    {
        var response = await SendAsync(client, HttpMethod.Get, path, accessToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }
}
