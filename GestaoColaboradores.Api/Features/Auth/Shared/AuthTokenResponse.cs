using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Infrastructure.Identity;

namespace GestaoColaboradores.Api.Features.Auth.Shared;

/// <summary>Access token devolvido ao cliente. O refresh token nunca aparece no corpo: vai no cookie HttpOnly.</summary>
/// <param name="AccessToken">Enviar em <c>Authorization: Bearer {accessToken}</c>; manter apenas em memória.</param>
/// <param name="TokenType">Sempre <c>Bearer</c>.</param>
/// <param name="ExpiresIn">Segundos até expirar; depois disso, chamar <c>POST /api/v1/auth/refresh</c>.</param>
/// <param name="TenantId">Tenant ativo da sessão; <c>null</c> quando é preciso escolher um (<c>POST /api/v1/auth/switch-tenant</c>).</param>
/// <param name="TenantRole">Papel no tenant ativo (<c>Owner</c>, <c>Admin</c>, <c>Member</c>), quando houver.</param>
public sealed record AuthTokenResponse(string AccessToken, string TokenType, long ExpiresIn, Guid? TenantId, string? TenantRole);

/// <summary>Mensagens públicas da autenticação, propositalmente genéricas.</summary>
public static class AuthMessages
{
    /// <summary>Única resposta para usuário inexistente, inativo, bloqueado ou senha errada.</summary>
    public const string InvalidCredentials = "E-mail ou senha inválidos.";

    /// <summary>Refresh token ausente, expirado, revogado ou de usuário inativo.</summary>
    public const string SessionExpired = "Sessão expirada. Entre novamente.";
}

/// <summary>Tradução das credenciais emitidas em resposta HTTP.</summary>
public static class AuthTokenHttpExtensions
{
    /// <summary>Sucesso → grava o cookie de renovação e devolve o access token; falha → ProblemDetails.</summary>
    public static IResult ToTokenHttpResult(this Result<IssuedTokens> result, HttpResponse response) =>
        result.Match<IResult>(
            tokens =>
            {
                RefreshTokenCookie.Write(response, tokens);
                return TypedResults.Ok(new AuthTokenResponse(tokens.AccessToken, "Bearer", tokens.AccessTokenExpiresIn, tokens.Tenant?.TenantId, tokens.Tenant?.Role.ToString()));
            },
            (message, status) =>
            {
                if (status == StatusCodes.Status401Unauthorized)
                    RefreshTokenCookie.Delete(response);
                return TypedResults.Problem(detail: message, statusCode: status);
            });
}
