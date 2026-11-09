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
