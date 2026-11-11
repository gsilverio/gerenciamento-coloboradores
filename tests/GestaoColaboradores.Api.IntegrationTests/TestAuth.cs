using System.Net.Http.Json;
using System.Text.Json;

namespace GestaoColaboradores.Api.IntegrationTests;

/// <summary>Atalhos de autenticação dos testes. Credenciais fictícias, válidas apenas nos bancos temporários.</summary>
public static class TestAuth
{
    /// <summary>Senha inicial entregue pelo provisionamento.</summary>
    public const string InitialPassword = "cavalo bateria grampo 01";

    /// <summary>Senha definida pelo usuário no primeiro acesso.</summary>
    public const string ChosenPassword = "cavalo bateria grampo 02";

    /// <summary>Nome usado nos usuários de teste (não aparece nas senhas acima).</summary>
    public const string DisplayName = "Pessoa Fictícia";

    /// <summary>Nome do cookie de renovação.</summary>
    public const string RefreshCookie = "__Secure-gc.refresh";

    /// <summary>E-mail fictício único.</summary>
    public static string NewEmail() => $"usuario-{Guid.CreateVersion7().ToString("N")[^10..]}@exemplo.test";

    /// <summary>Requisição de provisionamento com a chave dos testes.</summary>
    public static Task<HttpResponseMessage> ProvisionAsync(HttpClient client, string email, string password = InitialPassword, string? key = ApiFactory.ProvisioningKey)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/users")
        {
            Content = JsonContent.Create(new { email, displayName = DisplayName, initialPassword = password })
        };
        if (key is not null)
            request.Headers.Add("X-Provisioning-Key", key);
        return client.SendAsync(request);
    }

    /// <summary>Requisição de login.</summary>
    public static Task<HttpResponseMessage> LoginAsync(HttpClient client, string email, string password) =>
        client.PostAsJsonAsync("/api/v1/auth/login", new { email, password });

    /// <summary>Requisição de troca de senha com o access token informado.</summary>
    public static Task<HttpResponseMessage> ChangePasswordAsync(HttpClient client, string accessToken, string currentPassword, string newPassword)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/change-password")
        {
            Content = JsonContent.Create(new { currentPassword, newPassword })
        };
        request.Headers.Authorization = new("Bearer", accessToken);
        return client.SendAsync(request);
    }

    /// <summary>Lê o access token de uma resposta de sucesso.</summary>
    public static async Task<string> ReadAccessTokenAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        return body.GetProperty("accessToken").GetString() ?? throw new InvalidOperationException("Resposta sem accessToken.");
    }

    /// <summary>Valor do refresh token gravado em <c>Set-Cookie</c>.</summary>
    public static string ReadRefreshCookie(HttpResponseMessage response) =>
        response.Headers.GetValues("Set-Cookie")
            .Select(header => header.Split(';')[0])
            .First(pair => pair.StartsWith(RefreshCookie + "=", StringComparison.Ordinal))[(RefreshCookie.Length + 1)..];

    /// <summary>Renovação enviando explicitamente um refresh token (sem depender do cookie do cliente).</summary>
    public static Task<HttpResponseMessage> RefreshWithAsync(HttpClient clientWithoutCookies, string refreshToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        request.Headers.Add("Cookie", $"{RefreshCookie}={refreshToken}");
        return clientWithoutCookies.SendAsync(request);
    }

    /// <summary>Provisiona um usuário e faz login com a senha inicial; devolve e-mail e access token (troca de senha pendente).</summary>
    public static async Task<(string Email, string AccessToken)> CreatePendingUserAsync(HttpClient client)
    {
        var email = NewEmail();
        (await ProvisionAsync(client, email)).EnsureSuccessStatusCode();
        return (email, await ReadAccessTokenAsync(await LoginAsync(client, email, InitialPassword)));
    }

    /// <summary>Provisiona um usuário, conclui a troca de senha e devolve o access token liberado.</summary>
    public static async Task<string> CreateReadyUserAsync(HttpClient client)
    {
        var (_, pendingToken) = await CreatePendingUserAsync(client);
        return await ReadAccessTokenAsync(await ChangePasswordAsync(client, pendingToken, InitialPassword, ChosenPassword));
    }
}
