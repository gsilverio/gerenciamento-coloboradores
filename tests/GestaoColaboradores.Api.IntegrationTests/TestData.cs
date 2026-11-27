using System.Net.Http.Json;
using System.Text.Json;

namespace GestaoColaboradores.Api.IntegrationTests;

/// <summary>Dados fictícios e atalhos HTTP dos testes. Nunca usar dados reais.</summary>
public static class TestData
{
    private static int _sequence = 100_000_000;

    /// <summary>Gera um CPF fictício com dígitos verificadores válidos e único na execução.</summary>
    public static string NewCpf()
    {
        var baseDigits = Interlocked.Increment(ref _sequence).ToString("D9");
        var first = CheckDigit(baseDigits);
        var second = CheckDigit(baseDigits + first);
        return $"{baseDigits}{first}{second}";
    }

    /// <summary>Formata com máscara (000.000.000-00).</summary>
    public static string Masked(string cpf) => $"{cpf[..3]}.{cpf[3..6]}.{cpf[6..9]}-{cpf[9..]}";

    /// <summary>Sufixo único para nomes de cadastros globais (funções), evitando colisão entre testes.</summary>
    public static string Unique(string name) => $"{name} {Guid.CreateVersion7().ToString("N")[^8..]}";

    /// <summary>Cria um evento e retorna seu JSON.</summary>
    public static async Task<JsonElement> CreateEventAsync(HttpClient client, string name = "ENEM 2026 – Bloco B")
    {
        var response = await client.PostAsJsonAsync("/api/v1/events", new { name, date = "2026-11-08", location = "UNIFANAP" });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>Cria uma função (nome tornado único) e retorna seu JSON.</summary>
    public static async Task<JsonElement> CreateRoleAsync(HttpClient client, string name = "Fiscal de sala")
    {
        var response = await client.PostAsJsonAsync("/api/v1/roles", new { name = Unique(name), description = (string?)null });
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    /// <summary>Aloca um colaborador e retorna a resposta HTTP.</summary>
    public static Task<HttpResponseMessage> AddStaffAsync(HttpClient client, Guid eventId, object body) =>
        client.PostAsJsonAsync($"/api/v1/events/{eventId}/staff", body);

    /// <summary>Código do link de cadastro da empresa do cliente: o atual, se ainda vale, ou um gerado agora.</summary>
    public static async Task<string> SignUpCodeAsync(HttpClient client)
    {
        var current = await client.GetFromJsonAsync<JsonElement>("/api/v1/collaborators/sign-up-link");
        if (current.GetProperty("code").ValueKind == JsonValueKind.String && !current.GetProperty("isExpired").GetBoolean())
            return current.GetProperty("code").GetString()!;
        var version = current.GetProperty("version").ValueKind == JsonValueKind.Null ? (Guid?)null : current.Id("version");
        var issued = await client.PostAsJsonAsync("/api/v1/collaborators/sign-up-link", new { keepCode = false, expectedVersion = version });
        issued.EnsureSuccessStatusCode();
        return (await issued.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;
    }

    /// <summary>Endereço do cadastro público ("Trabalhe Conosco") da empresa do cliente.</summary>
    public static async Task<string> SignUpPathAsync(HttpClient client) => $"/api/v1/sign-up-links/{await SignUpCodeAsync(client)}/collaborators";

    /// <summary>Lê o Guid de uma propriedade.</summary>
    public static Guid Id(this JsonElement element, string property = "id") => element.GetProperty(property).GetGuid();

    private static int CheckDigit(string digits)
    {
        var sum = 0;
        for (var i = 0; i < digits.Length; i++)
            sum += (digits[i] - '0') * (digits.Length + 1 - i);
        var remainder = sum % 11;
        return remainder < 2 ? 0 : 11 - remainder;
    }
}
