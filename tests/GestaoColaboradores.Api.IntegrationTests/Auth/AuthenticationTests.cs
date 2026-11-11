using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace GestaoColaboradores.Api.IntegrationTests.Auth;

[Collection(ApiCollection.Name)]
public sealed class AuthenticationTests(ApiFixture fixture)
{
    [Fact]
    public async Task Protected_route_without_token_returns_401_problem_details()
    {
        using var client = fixture.CreateAnonymousClient();

        var response = await client.GetAsync("/api/v1/roles");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Forged_token_returns_401()
    {
        using var client = fixture.CreateAnonymousClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "token-inventado");

        var response = await client.GetAsync("/api/v1/roles");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Wrong_password_and_unknown_email_get_identical_responses()
    {
        using var client = fixture.CreateAnonymousClient();
        var (email, _) = await TestAuth.CreatePendingUserAsync(client);

        var wrongPassword = await TestAuth.LoginAsync(client, email, "senha completamente errada");
        var unknownEmail = await TestAuth.LoginAsync(client, TestAuth.NewEmail(), "senha completamente errada");

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        var wrongPasswordDetail = await DetailAsync(wrongPassword);
        Assert.Equal(wrongPasswordDetail, await DetailAsync(unknownEmail));
        Assert.Equal("E-mail ou senha inválidos.", wrongPasswordDetail);
    }

    [Fact]
    public async Task Initial_password_blocks_api_until_changed_and_change_is_persisted()
    {
        using var client = fixture.CreateAnonymousClient();
        var (email, pendingToken) = await TestAuth.CreatePendingUserAsync(client);

        var blocked = await SendAsync(client, HttpMethod.Get, "/api/v1/roles", pendingToken);
        var me = await (await SendAsync(client, HttpMethod.Get, "/api/v1/auth/me", pendingToken)).Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        Assert.True(me.GetProperty("mustChangePassword").GetBoolean());
        Assert.Equal(email, me.GetProperty("email").GetString());

        var changed = await TestAuth.ChangePasswordAsync(client, pendingToken, TestAuth.InitialPassword, TestAuth.ChosenPassword);
        var newToken = await TestAuth.ReadAccessTokenAsync(changed);

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(client, HttpMethod.Get, "/api/v1/roles", newToken)).StatusCode);
        var user = await FindUserAsync(email);
        Assert.False(user.MustChangePassword);
        Assert.Equal(HttpStatusCode.Unauthorized, (await TestAuth.LoginAsync(client, email, TestAuth.InitialPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await TestAuth.LoginAsync(client, email, TestAuth.ChosenPassword)).StatusCode);
    }

    [Theory]
    [InlineData("curta")]
    [InlineData("123456789012")]
    [InlineData("aaaaaaaaaaaaaaaa")]
    public async Task Weak_new_password_is_rejected_and_initial_password_stays_valid(string weakPassword)
    {
        using var client = fixture.CreateAnonymousClient();
        var (email, pendingToken) = await TestAuth.CreatePendingUserAsync(client);

        var response = await TestAuth.ChangePasswordAsync(client, pendingToken, TestAuth.InitialPassword, weakPassword);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True((await FindUserAsync(email)).MustChangePassword);
        Assert.Equal(HttpStatusCode.OK, (await TestAuth.LoginAsync(client, email, TestAuth.InitialPassword)).StatusCode);
    }

    [Fact]
    public async Task Refresh_token_travels_only_in_httponly_cookie_and_renews_session()
    {
        using var client = fixture.CreateAnonymousClient();
        var (email, pendingToken) = await TestAuth.CreatePendingUserAsync(client);
        await TestAuth.ChangePasswordAsync(client, pendingToken, TestAuth.InitialPassword, TestAuth.ChosenPassword);

        var login = await TestAuth.LoginAsync(client, email, TestAuth.ChosenPassword);
        var body = await login.Content.ReadAsStringAsync();
        var setCookie = login.Headers.GetValues("Set-Cookie").Single(h => h.StartsWith(TestAuth.RefreshCookie, StringComparison.Ordinal)).ToLowerInvariant();

        Assert.DoesNotContain("refresh", body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", setCookie);
        Assert.Contains("secure", setCookie);
        Assert.Contains("samesite=strict", setCookie);
        Assert.Contains("path=/api/v1/auth", setCookie);
        Assert.Equal("no-store", login.Headers.CacheControl?.ToString());

        // O cliente reenvia o cookie automaticamente, como o navegador.
        var refreshed = await client.PostAsync("/api/v1/auth/refresh", null);
        var renewedToken = await TestAuth.ReadAccessTokenAsync(refreshed);

        Assert.Equal(HttpStatusCode.OK, (await SendAsync(client, HttpMethod.Get, "/api/v1/roles", renewedToken)).StatusCode);
    }

    [Fact]
    public async Task Refresh_without_cookie_or_with_access_token_in_place_of_refresh_returns_401()
    {
        using var client = NoCookieClient();
        using var setup = fixture.CreateAnonymousClient();
        var accessToken = await TestAuth.CreateReadyUserAsync(setup);

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PostAsync("/api/v1/auth/refresh", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await TestAuth.RefreshWithAsync(client, accessToken)).StatusCode);
    }

    [Fact]
    public async Task Logout_revokes_refresh_tokens_issued_before_it()
    {
        using var client = fixture.CreateAnonymousClient();
        using var attacker = NoCookieClient();
        var (email, pendingToken) = await TestAuth.CreatePendingUserAsync(client);
        await TestAuth.ChangePasswordAsync(client, pendingToken, TestAuth.InitialPassword, TestAuth.ChosenPassword);
        var login = await TestAuth.LoginAsync(client, email, TestAuth.ChosenPassword);
        var refreshToken = TestAuth.ReadRefreshCookie(login);
        var stampBefore = (await FindUserAsync(email)).SecurityStamp;

        Assert.Equal(HttpStatusCode.OK, (await TestAuth.RefreshWithAsync(attacker, refreshToken)).StatusCode);

        var logout = await client.PostAsync("/api/v1/auth/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await TestAuth.RefreshWithAsync(attacker, refreshToken)).StatusCode);
        Assert.NotEqual(stampBefore, (await FindUserAsync(email)).SecurityStamp);
    }

    [Fact]
    public async Task Changing_password_revokes_other_sessions()
    {
        using var first = fixture.CreateAnonymousClient();
        using var second = NoCookieClient();
        var (email, pendingToken) = await TestAuth.CreatePendingUserAsync(first);
        var otherSessionRefresh = TestAuth.ReadRefreshCookie(await TestAuth.LoginAsync(first, email, TestAuth.InitialPassword));

        await TestAuth.ChangePasswordAsync(first, pendingToken, TestAuth.InitialPassword, TestAuth.ChosenPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, (await TestAuth.RefreshWithAsync(second, otherSessionRefresh)).StatusCode);
    }

    [Fact]
    public async Task Five_failures_lock_account_even_for_correct_password()
    {
        using var client = fixture.CreateAnonymousClient();
        var (email, _) = await TestAuth.CreatePendingUserAsync(client);

        for (var attempt = 0; attempt < 5; attempt++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await TestAuth.LoginAsync(client, email, $"tentativa errada {attempt}")).StatusCode);
        var withCorrectPassword = await TestAuth.LoginAsync(client, email, TestAuth.InitialPassword);

        Assert.Equal(HttpStatusCode.Unauthorized, withCorrectPassword.StatusCode);
        Assert.Equal("E-mail ou senha inválidos.", await DetailAsync(withCorrectPassword));
        Assert.NotNull((await FindUserAsync(email)).LockoutEnd);
    }

    [Fact]
    public async Task Inactive_user_cannot_log_in_or_refresh()
    {
        using var client = fixture.CreateAnonymousClient();
        using var noCookies = NoCookieClient();
        var (email, _) = await TestAuth.CreatePendingUserAsync(client);
        var refreshToken = TestAuth.ReadRefreshCookie(await TestAuth.LoginAsync(client, email, TestAuth.InitialPassword));
        var userId = (await FindUserAsync(email)).Id;

        await using (var scope = fixture.Api.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Users.Where(u => u.Id == userId).ExecuteUpdateAsync(s => s.SetProperty(u => u.IsActive, false));
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await TestAuth.LoginAsync(client, email, TestAuth.InitialPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await TestAuth.RefreshWithAsync(noCookies, refreshToken)).StatusCode);
    }

    [Fact]
    public async Task Api_responses_carry_security_headers()
    {
        using var client = fixture.CreateClient();

        var response = await client.GetAsync("/api/v1/roles");

        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", response.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", response.Headers.GetValues("Referrer-Policy").Single());
        Assert.Contains("default-src 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    private HttpClient NoCookieClient() =>
        fixture.Api.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = false });

    private static Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string url, string accessToken)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Authorization = new("Bearer", accessToken);
        return client.SendAsync(request);
    }

    private static async Task<string?> DetailAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString();

    private async Task<AppUser> FindUserAsync(string email)
    {
        await using var scope = fixture.Api.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        return await users.FindByEmailAsync(email) ?? throw new InvalidOperationException("Usuário não encontrado.");
    }
}
