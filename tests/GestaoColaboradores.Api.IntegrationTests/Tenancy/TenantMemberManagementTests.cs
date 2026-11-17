using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.IntegrationTests.Tenancy;

/// <summary>Papel, situação e redefinição de senha de usuários da empresa, com a regra do último Owner.</summary>
[Collection(ApiCollection.Name)]
public sealed class TenantMemberManagementTests(ApiFixture fixture)
{
    [Fact]
    public async Task Owner_changes_role_and_deactivation_takes_effect_on_the_next_request()
    {
        var company = await NewCompanyAsync();
        var member = await ReadyUserAsync(company.TenantId, "Member");
        var before = await SendAsync(member.Client, HttpMethod.Get, "/api/v1/tenant/members", member.Token);
        var listed = await FindMemberAsync(company, member.Email);

        var promoted = await UpdateAsync(company, listed, "Admin", isActive: true);
        var promotedBody = await promoted.Content.ReadFromJsonAsync<JsonElement>();
        var asAdmin = await SendAsync(member.Client, HttpMethod.Get, "/api/v1/tenant/members", member.Token);
        var stale = await UpdateAsync(company, listed, "Member", isActive: true);
        var deactivated = await UpdateAsync(company, promotedBody, "Admin", isActive: false);
        var afterDeactivation = await SendAsync(member.Client, HttpMethod.Get, "/api/v1/events", member.Token);
        var reactivated = await UpdateAsync(company, await deactivated.Content.ReadFromJsonAsync<JsonElement>(), "Admin", isActive: true);
        var afterReactivation = await SendAsync(member.Client, HttpMethod.Get, "/api/v1/events", member.Token);

        Assert.Equal(HttpStatusCode.Forbidden, before.StatusCode);
        Assert.Equal(HttpStatusCode.OK, promoted.StatusCode);
        Assert.Equal("Admin", promotedBody.GetProperty("role").GetString());
        Assert.NotEqual(listed.Id("version"), promotedBody.Id("version"));
        Assert.Equal(HttpStatusCode.OK, asAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, afterDeactivation.StatusCode);
        Assert.Equal(HttpStatusCode.OK, reactivated.StatusCode);
        Assert.Equal(HttpStatusCode.OK, afterReactivation.StatusCode);
        await fixture.InTenantAsync(company.TenantId, async dbContext =>
        {
            var stored = await dbContext.TenantMemberships.AsNoTracking().SingleAsync(m => m.Id == listed.Id("membershipId"));
            Assert.Equal(TenantRole.Admin, stored.Role);
            Assert.True(stored.IsActive);
        });
    }

    [Fact]
    public async Task Admin_only_activates_or_deactivates_members()
    {
        var company = await NewCompanyAsync();
        var admin = await ReadyUserAsync(company.TenantId, "Admin");
        var adminSession = company with { Client = admin.Client, Token = admin.Token };
        var member = await ReadyUserAsync(company.TenantId, "Member");
        var listedMember = await FindMemberAsync(company, member.Email);
        var listedOwner = await FindMemberAsync(company, company.OwnerEmail);

        var deactivated = await UpdateAsync(adminSession, listedMember, "Member", isActive: false);
        var promote = await UpdateAsync(adminSession, await deactivated.Content.ReadFromJsonAsync<JsonElement>(), "Admin", isActive: false);
        var deactivateOwner = await UpdateAsync(adminSession, listedOwner, "Owner", isActive: false);

        Assert.Equal(HttpStatusCode.OK, deactivated.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, promote.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, deactivateOwner.StatusCode);
        await fixture.InTenantAsync(company.TenantId, async dbContext =>
        {
            var storedMember = await dbContext.TenantMemberships.AsNoTracking().SingleAsync(m => m.Id == listedMember.Id("membershipId"));
            Assert.Equal(TenantRole.Member, storedMember.Role);
            Assert.False(storedMember.IsActive);
            Assert.True((await dbContext.TenantMemberships.AsNoTracking().SingleAsync(m => m.Id == listedOwner.Id("membershipId"))).IsActiveOwner);
        });
    }

    [Fact]
    public async Task Last_active_owner_cannot_be_demoted_or_deactivated()
    {
        var company = await NewCompanyAsync();
        var self = await FindMemberAsync(company, company.OwnerEmail);

        var demoteSelf = await UpdateAsync(company, self, "Admin", isActive: true);
        var deactivateSelf = await UpdateAsync(company, self, "Owner", isActive: false);
        var second = await ReadyUserAsync(company.TenantId, "Owner");
        var demotedWithAnother = await UpdateAsync(company, self, "Admin", isActive: true);
        var secondSession = company with { Client = second.Client, Token = second.Token };
        var demoteLast = await UpdateAsync(secondSession, await FindMemberAsync(secondSession, second.Email), "Member", isActive: true);

        Assert.Equal(HttpStatusCode.Conflict, demoteSelf.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, deactivateSelf.StatusCode);
        Assert.Equal(HttpStatusCode.OK, demotedWithAnother.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, demoteLast.StatusCode);
        await fixture.InTenantAsync(company.TenantId, async dbContext =>
        {
            var owners = await dbContext.TenantMemberships.AsNoTracking().CountAsync(m => m.IsActive && m.Role == TenantRole.Owner);
            Assert.Equal(1, owners);
        });
    }

    [Fact]
    public async Task Two_owners_demoting_each_other_at_once_keep_one_owner()
    {
        var company = await NewCompanyAsync();
        var second = await ReadyUserAsync(company.TenantId, "Owner");
        var secondSession = company with { Client = second.Client, Token = second.Token };
        var first = await FindMemberAsync(company, company.OwnerEmail);
        var other = await FindMemberAsync(company, second.Email);

        var results = await Task.WhenAll(
            UpdateAsync(company, other, "Admin", isActive: true),
            UpdateAsync(secondSession, first, "Admin", isActive: true));

        // Quem perde a corrida recebe 409 (último Owner) ou, se a requisição começou depois da gravação da outra,
        // 403 (já rebaixado a Admin, não altera Owner). Nunca as duas passam.
        Assert.Single(results, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(results, r => r.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.Forbidden);
        await fixture.InTenantAsync(company.TenantId, async dbContext =>
            Assert.Equal(1, await dbContext.TenantMemberships.AsNoTracking().CountAsync(m => m.IsActive && m.Role == TenantRole.Owner)));
    }

    [Fact]
    public async Task Membership_of_another_tenant_is_not_found_and_stays_unchanged()
    {
        var company = await NewCompanyAsync();
        var other = await NewCompanyAsync();
        var foreign = await FindMemberAsync(other, other.OwnerEmail);

        var update = await UpdateAsync(company, foreign, "Member", isActive: false);
        var reset = await ResetAsync(company, foreign, "provisoria segura 2026");

        Assert.Equal(HttpStatusCode.NotFound, update.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, reset.StatusCode);
        await fixture.InTenantAsync(other.TenantId, async dbContext =>
            Assert.True((await dbContext.TenantMemberships.AsNoTracking().SingleAsync(m => m.Id == foreign.Id("membershipId"))).IsActiveOwner));
        using var login = fixture.CreateAnonymousClient();
        Assert.Equal(HttpStatusCode.OK, (await TestAuth.LoginAsync(login, other.OwnerEmail, TestAuth.ChosenPassword)).StatusCode);
    }

    [Fact]
    public async Task Owner_resets_password_of_exclusive_member_revoking_sessions()
    {
        var company = await NewCompanyAsync();
        var member = await ReadyUserAsync(company.TenantId, "Member");
        var refreshCookie = TestAuth.ReadRefreshCookie(await TestAuth.LoginAsync(member.Client, member.Email, TestAuth.ChosenPassword));
        const string temporary = "provisoria segura 2026";

        var reset = await ResetAsync(company, await FindMemberAsync(company, member.Email), temporary);
        using var anonymous = fixture.CreateAnonymousClient();
        var oldPassword = await TestAuth.LoginAsync(anonymous, member.Email, TestAuth.ChosenPassword);
        var newPassword = await TestAuth.LoginAsync(anonymous, member.Email, temporary);
        using var withoutCookies = fixture.CreateAnonymousClient();
        var oldSession = await TestAuth.RefreshWithAsync(withoutCookies, refreshCookie);
        var listedAfter = await FindMemberAsync(company, member.Email);

        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, oldPassword.StatusCode);
        Assert.Equal(HttpStatusCode.OK, newPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, oldSession.StatusCode);
        Assert.True(listedAfter.GetProperty("mustChangePassword").GetBoolean());
    }

    [Fact]
    public async Task Password_reset_is_refused_for_shared_users_own_account_and_admins_by_admins()
    {
        var company = await NewCompanyAsync();
        var shared = await ReadyUserAsync(company.TenantId, "Member");
        using (var platform = fixture.CreatePlatformAdminClient())
        {
            var other = await fixture.CreateTenantAsync();
            (await platform.PostAsJsonAsync($"/api/v1/platform/tenants/{other}/members",
                new { email = shared.Email, displayName = TestAuth.DisplayName, initialPassword = TestAuth.InitialPassword, role = "Member" }))
                .EnsureSuccessStatusCode();
        }

        var admin = await ReadyUserAsync(company.TenantId, "Admin");
        var anotherAdmin = await ReadyUserAsync(company.TenantId, "Admin");
        var adminSession = company with { Client = admin.Client, Token = admin.Token };
        const string temporary = "provisoria segura 2026";

        var sharedReset = await ResetAsync(company, await FindMemberAsync(company, shared.Email), temporary);
        var ownReset = await ResetAsync(company, await FindMemberAsync(company, company.OwnerEmail), temporary);
        var adminResetsAdmin = await ResetAsync(adminSession, await FindMemberAsync(company, anotherAdmin.Email), temporary);
        var weak = await ResetAsync(company, await FindMemberAsync(company, admin.Email), "curta");

        Assert.Equal(HttpStatusCode.Forbidden, sharedReset.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, ownReset.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, adminResetsAdmin.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, weak.StatusCode);
        using var login = fixture.CreateAnonymousClient();
        Assert.Equal(HttpStatusCode.OK, (await TestAuth.LoginAsync(login, shared.Email, TestAuth.ChosenPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await TestAuth.LoginAsync(login, anotherAdmin.Email, TestAuth.ChosenPassword)).StatusCode);
    }

    /// <summary>Empresa criada pela plataforma, com o único Owner já logado e com a senha trocada.</summary>
    private sealed record Company(Guid TenantId, string OwnerEmail, HttpClient Client, string Token);

    private sealed record ReadyUser(string Email, HttpClient Client, string Token);

    private async Task<Company> NewCompanyAsync()
    {
        var ownerEmail = TestAuth.NewEmail();
        using var platform = fixture.CreatePlatformAdminClient();
        var created = await platform.PostAsJsonAsync("/api/v1/platform/tenants", new
        {
            name = "Empresa de teste",
            slug = $"empresa-{Guid.CreateVersion7().ToString("N")[^10..]}",
            owner = new { email = ownerEmail, displayName = TestAuth.DisplayName, initialPassword = TestAuth.InitialPassword },
        });
        created.EnsureSuccessStatusCode();
        var client = fixture.CreateAnonymousClient();
        var pending = await TestAuth.ReadAccessTokenAsync(await TestAuth.LoginAsync(client, ownerEmail, TestAuth.InitialPassword));
        var token = await TestAuth.ReadAccessTokenAsync(await TestAuth.ChangePasswordAsync(client, pending, TestAuth.InitialPassword, TestAuth.ChosenPassword));
        return new Company((await created.Content.ReadFromJsonAsync<JsonElement>()).Id(), ownerEmail, client, token);
    }

    private async Task<ReadyUser> ReadyUserAsync(Guid tenantId, string role)
    {
        var client = fixture.CreateAnonymousClient();
        var (email, pending) = await fixture.CreatePendingUserAsync(client, tenantId, role);
        var token = await TestAuth.ReadAccessTokenAsync(await TestAuth.ChangePasswordAsync(client, pending, TestAuth.InitialPassword, TestAuth.ChosenPassword));
        return new ReadyUser(email, client, token);
    }

    private static async Task<JsonElement> FindMemberAsync(Company session, string email)
    {
        var response = await SendAsync(session.Client, HttpMethod.Get, $"/api/v1/tenant/members?search={Uri.EscapeDataString(email)}", session.Token);
        response.EnsureSuccessStatusCode();
        return Assert.Single((await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("items").EnumerateArray());
    }

    private static Task<HttpResponseMessage> UpdateAsync(Company session, JsonElement member, string role, bool isActive) =>
        SendAsync(session.Client, HttpMethod.Put, $"/api/v1/tenant/members/{member.Id("membershipId")}", session.Token,
            new { role, isActive, expectedVersion = member.Id("version") });

    private static Task<HttpResponseMessage> ResetAsync(Company session, JsonElement member, string temporaryPassword) =>
        SendAsync(session.Client, HttpMethod.Post, $"/api/v1/tenant/members/{member.Id("membershipId")}/password-reset", session.Token,
            new { temporaryPassword });

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string accessToken, object? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return client.SendAsync(request);
    }
}
