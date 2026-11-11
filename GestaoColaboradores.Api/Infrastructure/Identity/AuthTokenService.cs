using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GestaoColaboradores.Api.Infrastructure.Identity;

/// <summary>Credenciais emitidas para uma sessão. O refresh token só sai da API dentro do cookie HttpOnly.</summary>
/// <param name="AccessToken">Token enviado em <c>Authorization: Bearer</c>.</param>
/// <param name="AccessTokenExpiresIn">Segundos até o access token expirar.</param>
/// <param name="RefreshToken">Token de renovação (gravado apenas em cookie).</param>
/// <param name="RefreshTokenLifetime">Validade do refresh token a partir da emissão.</param>
public sealed record IssuedTokens(string AccessToken, long AccessTokenExpiresIn, string RefreshToken, TimeSpan RefreshTokenLifetime);

/// <summary>
/// Emite e valida os tokens do esquema bearer nativo do Identity, usando os mesmos protetores do
/// <c>BearerTokenHandler</c>: o access token emitido aqui é aceito pela autenticação padrão, e access e refresh
/// têm propósitos de proteção distintos (um não serve no lugar do outro).
/// </summary>
public sealed class AuthTokenService(
    IOptionsMonitor<BearerTokenOptions> bearerOptions,
    SignInManager<AppUser> signInManager,
    TimeProvider clock)
{
    /// <summary>Gera um par novo de tokens com as claims atuais do usuário (inclui o security stamp).</summary>
    public async Task<IssuedTokens> IssueAsync(AppUser user)
    {
        var options = bearerOptions.Get(IdentityConstants.BearerScheme);
        var principal = await signInManager.CreateUserPrincipalAsync(user);
        var now = clock.GetUtcNow();
        var accessExpires = now + options.BearerTokenExpiration;
        var refreshExpires = now + options.RefreshTokenExpiration;

        var accessToken = options.BearerTokenProtector.Protect(new AuthenticationTicket(
            principal, new AuthenticationProperties { ExpiresUtc = accessExpires }, $"{IdentityConstants.BearerScheme}:AccessToken"));
        var refreshToken = options.RefreshTokenProtector.Protect(new AuthenticationTicket(
            principal, new AuthenticationProperties { ExpiresUtc = refreshExpires }, $"{IdentityConstants.BearerScheme}:RefreshToken"));

        return new IssuedTokens(accessToken, (long)options.BearerTokenExpiration.TotalSeconds, refreshToken, options.RefreshTokenExpiration);
    }

    /// <summary>
    /// Valida o refresh token: assinatura, expiração, security stamp (revogação) e usuário ativo.
    /// Retorna o usuário ou <c>null</c> para qualquer falha, sem distinguir o motivo.
    /// </summary>
    public async Task<AppUser?> ValidateRefreshTokenAsync(string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return null;

        var options = bearerOptions.Get(IdentityConstants.BearerScheme);
        var ticket = options.RefreshTokenProtector.Unprotect(refreshToken);
        if (ticket?.Properties.ExpiresUtc is not { } expiresUtc || clock.GetUtcNow() >= expiresUtc)
            return null;

        var user = await signInManager.ValidateSecurityStampAsync(ticket.Principal);
        return user is { IsActive: true } ? user : null;
    }
}
