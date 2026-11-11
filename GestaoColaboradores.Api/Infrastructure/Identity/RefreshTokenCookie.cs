namespace GestaoColaboradores.Api.Infrastructure.Identity;

/// <summary>
/// Cookie que transporta o refresh token. <c>HttpOnly</c> impede leitura por JavaScript (contenção de XSS),
/// <c>SameSite=Strict</c> impede envio a partir de outros sites (CSRF) e o caminho restrito evita que ele
/// acompanhe as demais requisições da API.
/// </summary>
public static class RefreshTokenCookie
{
    /// <summary>Nome do cookie; o prefixo <c>__Secure-</c> obriga o navegador a só aceitá-lo com <c>Secure</c>.</summary>
    public const string Name = "__Secure-gc.refresh";

    /// <summary>Único caminho para o qual o navegador envia o cookie.</summary>
    public const string Path = "/api/v1/auth";

    /// <summary>Lê o refresh token da requisição.</summary>
    public static string? Read(HttpRequest request) => request.Cookies[Name];

    /// <summary>Grava o refresh token emitido.</summary>
    public static void Write(HttpResponse response, IssuedTokens tokens) =>
        response.Cookies.Append(Name, tokens.RefreshToken, Options(tokens.RefreshTokenLifetime));

    /// <summary>Remove o cookie do navegador.</summary>
    public static void Delete(HttpResponse response) => response.Cookies.Delete(Name, Options(null));

    // Max-Age (relativo) em vez de Expires (absoluto): não depende de o relógio do navegador bater com o do servidor.
    private static CookieOptions Options(TimeSpan? maxAge) => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = Path,
        MaxAge = maxAge,
        IsEssential = true
    };
}
