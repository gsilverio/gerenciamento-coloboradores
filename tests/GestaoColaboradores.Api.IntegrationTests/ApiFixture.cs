using System.Net.Http.Headers;
using System.Net.Http.Json;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace GestaoColaboradores.Api.IntegrationTests;

/// <summary>
/// API com banco PostgreSQL próprio (mesmo provedor de produção, ver <see cref="TestDatabase"/>), compartilhado pela coleção.
/// Na subida provisiona o administrador da plataforma (chave de provisionamento) e, por ele, um Owner do tenant padrão,
/// cujo access token é usado por <see cref="CreateClient"/>. Cada teste cria os próprios dados, isolando-os.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private string? _connectionString;
    private readonly string _keysPath = Path.Combine(Path.GetTempPath(), $"gestao-colaboradores-tests-keys-{Guid.CreateVersion7():N}");
    private readonly IReadOnlyDictionary<string, string?>? _settings;
    private readonly bool _authenticate;
    private string? _accessToken;
    private string? _platformAdminToken;

    /// <summary>Fixture padrão da coleção, já autenticada.</summary>
    public ApiFixture() : this(null, authenticate: true)
    {
    }

    private ApiFixture(IReadOnlyDictionary<string, string?>? settings, bool authenticate)
    {
        _settings = settings;
        _authenticate = authenticate;
    }

    /// <summary>Host da API.</summary>
    public ApiFactory Api { get; private set; } = null!;

    /// <summary>Sobe um host isolado (banco e chaves próprios) com configurações específicas, sem usuário provisionado.</summary>
    public static async Task<ApiFixture> StartIsolatedAsync(IReadOnlyDictionary<string, string?> settings)
    {
        var fixture = new ApiFixture(settings, authenticate: false);
        await fixture.InitializeAsync();
        return fixture;
    }

    /// <summary>Cliente HTTPS (necessário para o cookie <c>Secure</c>) com o access token do usuário de teste.</summary>
    public HttpClient CreateClient()
    {
        var client = CreateAnonymousClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            _accessToken ?? throw new InvalidOperationException("Fixture iniciada sem usuário autenticado."));
        return client;
    }

    /// <summary>
    /// Executa <paramref name="action"/> com um <see cref="AppDbContext"/> cujo tenant ativo é <paramref name="tenantId"/>,
    /// como faria uma requisição daquele tenant. Usado para preparar e conferir dados de outro tenant.
    /// </summary>
    public async Task InTenantAsync(Guid tenantId, Func<AppDbContext, Task> action)
    {
        await using var scope = Api.Services.CreateAsyncScope();
        scope.ServiceProvider.GetRequiredService<TenantContext>().Set(tenantId, role: null);
        await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    /// <summary>Endereço do cadastro público ("Trabalhe Conosco") do tenant padrão, com o link atual ou um gerado agora.</summary>
    public async Task<string> SignUpPathAsync()
    {
        using var client = CreateClient();
        return await TestData.SignUpPathAsync(client);
    }

    /// <summary>Grava um link de cadastro válido (no relógio dos testes) para <paramref name="tenantId"/> e devolve o código.</summary>
    public async Task<string> IssueSignUpLinkAsync(Guid tenantId)
    {
        var link = SignUpLink.Issue(tenantId, Api.Services.GetRequiredService<TimeProvider>().GetUtcNow());
        await InTenantAsync(tenantId, async dbContext =>
        {
            dbContext.SignUpLinks.Add(link);
            await dbContext.SaveChangesAsync();
        });
        return link.Code;
    }

    /// <summary>Cria um tenant ativo extra (slug único) e devolve o Id.</summary>
    public async Task<Guid> CreateTenantAsync()
    {
        var created = Tenant.Create("Empresa de teste", $"empresa-{Guid.CreateVersion7().ToString("N")[^10..]}", DateTimeOffset.UtcNow);
        await using var scope = Api.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.Tenants.Add(created.Value);
        await dbContext.SaveChangesAsync();
        return created.Value.Id;
    }

    /// <summary>Cliente HTTPS sem credenciais; guarda cookies entre chamadas.</summary>
    public HttpClient CreateAnonymousClient() =>
        Api.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    /// <inheritdoc />
    public async Task InitializeAsync()
    {
        _connectionString = await TestDatabase.CreateAsync();
        Api = new ApiFactory(_connectionString, _keysPath, _settings);
        // Força a inicialização do host (aplica as migrations) antes dos testes.
        _ = Api.Server;
        if (!_authenticate)
            return;

        using var client = CreateAnonymousClient();
        var platformEmail = TestAuth.NewEmail();
        (await TestAuth.ProvisionAsync(client, platformEmail)).EnsureSuccessStatusCode();
        var pendingPlatform = await TestAuth.ReadAccessTokenAsync(await TestAuth.LoginAsync(client, platformEmail, TestAuth.InitialPassword));
        _platformAdminToken = await TestAuth.ReadAccessTokenAsync(
            await TestAuth.ChangePasswordAsync(client, pendingPlatform, TestAuth.InitialPassword, TestAuth.ChosenPassword));
        _accessToken = await CreateReadyUserAsync(client);
    }

    /// <summary>Cliente HTTPS com o access token do administrador da plataforma (sem tenant ativo).</summary>
    public HttpClient CreatePlatformAdminClient()
    {
        var client = CreateAnonymousClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer",
            _platformAdminToken ?? throw new InvalidOperationException("Fixture iniciada sem administrador da plataforma."));
        return client;
    }

    /// <summary>
    /// Inclui um usuário novo no tenant (padrão: o tenant padrão, como Owner) pela rota da plataforma e faz login com a
    /// senha inicial; devolve e-mail e access token (troca de senha pendente). O login usa <paramref name="client"/>,
    /// que guarda o cookie de renovação.
    /// </summary>
    public async Task<(string Email, string AccessToken)> CreatePendingUserAsync(HttpClient client, Guid? tenantId = null, string role = "Owner")
    {
        var email = TestAuth.NewEmail();
        using var platform = CreatePlatformAdminClient();
        var added = await platform.PostAsJsonAsync($"/api/v1/platform/tenants/{tenantId ?? DefaultTenant.Id}/members",
            new { email, displayName = TestAuth.DisplayName, initialPassword = TestAuth.InitialPassword, role });
        added.EnsureSuccessStatusCode();
        return (email, await TestAuth.ReadAccessTokenAsync(await TestAuth.LoginAsync(client, email, TestAuth.InitialPassword)));
    }

    /// <summary>Como <see cref="CreatePendingUserAsync"/>, concluindo a troca de senha; devolve o access token liberado.</summary>
    public async Task<string> CreateReadyUserAsync(HttpClient client, Guid? tenantId = null, string role = "Owner")
    {
        var (_, pendingToken) = await CreatePendingUserAsync(client, tenantId, role);
        return await TestAuth.ReadAccessTokenAsync(await TestAuth.ChangePasswordAsync(client, pendingToken, TestAuth.InitialPassword, TestAuth.ChosenPassword));
    }

    /// <inheritdoc />
    public async Task DisposeAsync()
    {
        await Api.DisposeAsync();
        if (_connectionString is not null)
            await TestDatabase.DropAsync(_connectionString);
        if (Directory.Exists(_keysPath))
            Directory.Delete(_keysPath, recursive: true);
    }
}

/// <summary>Coleção que compartilha a mesma API e o mesmo banco.</summary>
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFixture>
{
    /// <summary>Nome da coleção.</summary>
    public const string Name = "api";
}
