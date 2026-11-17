using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.IntegrationTests.Tenancy;

/// <summary>Tenant na sessão: escolha no login, troca, renovação por aba e perda de acesso imediata.</summary>
[Collection(ApiCollection.Name)]
public sealed class TenantSessionTests(ApiFixture fixture)
{
    [Fact]
    public async Task Single_tenant_user_enters_it_on_login_and_me_lists_it()
    {
        using var client = fixture.CreateAnonymousClient();
        var (email, accessToken) = await CreateReadyUserAsync(client);

        var login = await TestAuth.LoginAsync(client, email, TestAuth.ChosenPassword);
        var me = await GetAsync<JsonElement>(client, "/api/v1/auth/me", accessToken);

        Assert.Equal(DefaultTenant.Id, (await login.Content.ReadFromJsonAsync<JsonElement>()).Id("tenantId"));
        Assert.Equal(DefaultTenant.Id, me.GetProperty("activeTenant").Id());
        Assert.Equal("Owner", me.GetProperty("activeTenant").GetProperty("role").GetString());
        Assert.Equal(DefaultTenant.Slug, Assert.Single(me.GetProperty("tenants").EnumerateArray()).GetProperty("slug").GetString());
        Assert.False(me.GetProperty("isPlatformAdmin").GetBoolean());
    }

    [Fact]
    public async Task User_with_two_tenants_chooses_one_and_only_sees_its_data()
    {
        using var client = fixture.CreateAnonymousClient();
        var (email, firstToken) = await CreateReadyUserAsync(client);
        var userId = (await GetAsync<JsonElement>(client, "/api/v1/auth/me", firstToken)).Id();
        var otherTenant = await fixture.CreateTenantAsync();
        await AddMembershipAsync(otherTenant, userId, TenantRole.Member);
        var otherEvent = Event.Create(otherTenant, "Evento só da outra empresa", new DateOnly(2026, 12, 5), null, DateTimeOffset.UtcNow).Value;
        await fixture.InTenantAsync(otherTenant, async dbContext =>
        {
            dbContext.Events.Add(otherEvent);
            await dbContext.SaveChangesAsync();
        });

        var login = await (await TestAuth.LoginAsync(client, email, TestAuth.ChosenPassword)).Content.ReadFromJsonAsync<JsonElement>();
        var noTenantToken = login.GetProperty("accessToken").GetString()!;
        var blocked = await SendAsync(client, HttpMethod.Get, "/api/v1/events", noTenantToken);
        var me = await GetAsync<JsonElement>(client, "/api/v1/auth/me", noTenantToken);
        var switched = await SendAsync(client, HttpMethod.Post, "/api/v1/auth/switch-tenant", noTenantToken, new { tenantId = otherTenant });
        var otherToken = await TestAuth.ReadAccessTokenAsync(switched);
        var events = await GetAsync<JsonElement>(client, "/api/v1/events?pageSize=100", otherToken);

        Assert.Equal(JsonValueKind.Null, login.GetProperty("tenantId").ValueKind);
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        Assert.Contains("Selecione uma empresa para continuar.", await blocked.Content.ReadAsStringAsync());
        Assert.Equal(JsonValueKind.Null, me.GetProperty("activeTenant").ValueKind);
        Assert.Equal(2, me.GetProperty("tenants").GetArrayLength());
        Assert.Contains(TestAuth.RefreshCookie, string.Join(";", switched.Headers.GetValues("Set-Cookie")));
        var listed = Assert.Single(events.GetProperty("items").EnumerateArray());
        Assert.Equal(otherEvent.Id, listed.Id());
    }

    [Fact]
    public async Task Switching_to_a_tenant_without_access_is_refused()
    {
        using var client = fixture.CreateAnonymousClient();
        var (_, accessToken) = await CreateReadyUserAsync(client);
        var strangerTenant = await fixture.CreateTenantAsync();

        var unknown = await SendAsync(client, HttpMethod.Post, "/api/v1/auth/switch-tenant", accessToken, new { tenantId = Guid.CreateVersion7() });
        var stranger = await SendAsync(client, HttpMethod.Post, "/api/v1/auth/switch-tenant", accessToken, new { tenantId = strangerTenant });

        Assert.Equal(HttpStatusCode.Forbidden, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, stranger.StatusCode);
        var unknownDetail = (await unknown.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString();
        var strangerDetail = (await stranger.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString();
        Assert.Equal(unknownDetail, strangerDetail);
    }

    [Fact]
    public async Task Deactivated_membership_loses_access_on_the_next_request()
    {
        using var client = fixture.CreateAnonymousClient();
        var (_, accessToken) = await CreateReadyUserAsync(client);
        var userId = (await GetAsync<JsonElement>(client, "/api/v1/auth/me", accessToken)).Id();
        var before = await SendAsync(client, HttpMethod.Get, "/api/v1/events", accessToken);

        await fixture.InTenantAsync(DefaultTenant.Id, async dbContext =>
        {
            var membership = await dbContext.TenantMemberships.SingleAsync(m => m.UserId == userId && m.TenantId == DefaultTenant.Id);
            membership.Deactivate(DateTimeOffset.UtcNow);
            await dbContext.SaveChangesAsync();
        });
        var after = await SendAsync(client, HttpMethod.Get, "/api/v1/events", accessToken);
        var refreshed = await client.PostAsync("/api/v1/auth/refresh", null);

        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, after.StatusCode);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);
        Assert.Equal(JsonValueKind.Null, (await refreshed.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("tenantId").ValueKind);
    }

    [Fact]
    public async Task Refresh_keeps_the_tenant_sent_by_the_tab()
    {
        using var client = fixture.CreateAnonymousClient();
        var (_, accessToken) = await CreateReadyUserAsync(client);
        var userId = (await GetAsync<JsonElement>(client, "/api/v1/auth/me", accessToken)).Id();
        var otherTenant = await fixture.CreateTenantAsync();
        await AddMembershipAsync(otherTenant, userId, TenantRole.Admin);
        // Outra aba trocou para a outra empresa: o cookie (compartilhado) passa a guardar esse tenant.
        (await SendAsync(client, HttpMethod.Post, "/api/v1/auth/switch-tenant", accessToken, new { tenantId = otherTenant })).EnsureSuccessStatusCode();

        var keptByTab = await client.PostAsJsonAsync("/api/v1/auth/refresh", new { tenantId = DefaultTenant.Id });
        var fromCookie = await client.PostAsync("/api/v1/auth/refresh", null);

        Assert.Equal(DefaultTenant.Id, (await keptByTab.Content.ReadFromJsonAsync<JsonElement>()).Id("tenantId"));
        Assert.Equal(DefaultTenant.Id, (await fromCookie.Content.ReadFromJsonAsync<JsonElement>()).Id("tenantId"));
    }

    private async Task<(string Email, string AccessToken)> CreateReadyUserAsync(HttpClient client)
    {
        var (email, pendingToken) = await fixture.CreatePendingUserAsync(client);
        var ready = await TestAuth.ChangePasswordAsync(client, pendingToken, TestAuth.InitialPassword, TestAuth.ChosenPassword);
        return (email, await TestAuth.ReadAccessTokenAsync(ready));
    }

    private Task AddMembershipAsync(Guid tenantId, Guid userId, TenantRole role) =>
        fixture.InTenantAsync(tenantId, async dbContext =>
        {
            dbContext.TenantMemberships.Add(TenantMembership.Create(tenantId, userId, role, DateTimeOffset.UtcNow));
            await dbContext.SaveChangesAsync();
        });

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, string accessToken, object? body = null)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (body is not null)
            request.Content = JsonContent.Create(body);
        return client.SendAsync(request);
    }

    private static async Task<T> GetAsync<T>(HttpClient client, string path, string accessToken)
    {
        var response = await SendAsync(client, HttpMethod.Get, path, accessToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }
}
