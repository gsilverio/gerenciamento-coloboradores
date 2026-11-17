using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using GestaoColaboradores.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;

namespace GestaoColaboradores.Api.IntegrationTests.Auth;

[Collection(ApiCollection.Name)]
public sealed class ProvisioningTests(ApiFixture fixture)
{
    [Fact]
    public async Task Valid_key_creates_platform_admin_without_tenant_with_hashed_password_and_pending_change()
    {
        using var client = fixture.CreateAnonymousClient();
        var email = TestAuth.NewEmail();

        var response = await TestAuth.ProvisionAsync(client, email);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(email, body.GetProperty("email").GetString());
        Assert.True(body.GetProperty("mustChangePassword").GetBoolean());

        await using var scope = fixture.Api.Services.CreateAsyncScope();
        var user = await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync(email);
        Assert.NotNull(user);
        Assert.True(user.IsActive);
        Assert.True(user.IsPlatformAdmin);
        Assert.True(user.MustChangePassword);
        Assert.Equal(TestAuth.DisplayName, user.DisplayName);
        Assert.Equal(7, user.Id.Version);
        Assert.NotNull(user.PasswordHash);
        Assert.DoesNotContain(TestAuth.InitialPassword, user.PasswordHash);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("chave-errada-mas-com-tamanho-suficiente-000")]
    public async Task Missing_or_wrong_key_returns_401_and_creates_nothing(string? key)
    {
        using var client = fixture.CreateAnonymousClient();
        var email = TestAuth.NewEmail();

        var response = await TestAuth.ProvisionAsync(client, email, key: key);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await using var scope = fixture.Api.Services.CreateAsyncScope();
        Assert.Null(await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync(email));
    }

    [Fact]
    public async Task Duplicate_email_returns_409()
    {
        using var client = fixture.CreateAnonymousClient();
        var email = TestAuth.NewEmail();
        await TestAuth.ProvisionAsync(client, email);

        var duplicate = await TestAuth.ProvisionAsync(client, email.ToUpperInvariant());

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Theory]
    [InlineData("curta")]
    [InlineData("senha1234567")]
    public async Task Weak_initial_password_returns_400(string password)
    {
        using var client = fixture.CreateAnonymousClient();

        var response = await TestAuth.ProvisionAsync(client, TestAuth.NewEmail(), password);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Password_containing_email_is_rejected()
    {
        using var client = fixture.CreateAnonymousClient();
        var email = TestAuth.NewEmail();

        var response = await TestAuth.ProvisionAsync(client, email, $"{email.Split('@')[0]} e mais texto");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
