using System.Security.Claims;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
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
/// <param name="Tenant">Tenant e papel da sessão, ou <c>null</c> quando o usuário ainda precisa escolher um.</param>
public sealed record IssuedTokens(string AccessToken, long AccessTokenExpiresIn, string RefreshToken, TimeSpan RefreshTokenLifetime, SessionTenant? Tenant);

/// <summary>Dono de um refresh token válido e o tenant que a sessão usava.</summary>
/// <param name="User">Usuário ativo.</param>
/// <param name="TenantId">Tenant gravado no token, quando houver.</param>
public sealed record RefreshTokenOwner(AppUser User, Guid? TenantId);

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
    /// <summary>
    /// Gera um par novo de tokens com as claims atuais do usuário (inclui o security stamp), o tenant ativo e o papel nele.
    /// O tenant já deve ter sido validado pelo chamador (<c>TenantAccess</c>); a cada requisição o servidor confere
    /// vínculo e papel no banco, que prevalece sobre o token.
    /// </summary>
    public async Task<IssuedTokens> IssueAsync(AppUser user, SessionTenant? tenant)
    {
        var options = bearerOptions.Get(IdentityConstants.BearerScheme);
        var principal = await signInManager.CreateUserPrincipalAsync(user);
        if (tenant is not null && principal.Identity is ClaimsIdentity identity)
        {
            identity.AddClaim(new Claim(AppClaimTypes.TenantId, tenant.TenantId.ToString()));
            identity.AddClaim(new Claim(AppClaimTypes.TenantRole, tenant.Role.ToString()));
        }
        var now = clock.GetUtcNow();
        var accessExpires = now + options.BearerTokenExpiration;
        var refreshExpires = now + options.RefreshTokenExpiration;

        var accessToken = options.BearerTokenProtector.Protect(new AuthenticationTicket(
            principal, new AuthenticationProperties { ExpiresUtc = accessExpires }, $"{IdentityConstants.BearerScheme}:AccessToken"));
        var refreshToken = options.RefreshTokenProtector.Protect(new AuthenticationTicket(
            principal, new AuthenticationProperties { ExpiresUtc = refreshExpires }, $"{IdentityConstants.BearerScheme}:RefreshToken"));

        return new IssuedTokens(accessToken, (long)options.BearerTokenExpiration.TotalSeconds, refreshToken, options.RefreshTokenExpiration, tenant);
    }

    /// <summary>
    /// Valida o refresh token: assinatura, expiração, security stamp (revogação) e usuário ativo.
    /// Retorna o usuário e o tenant da sessão, ou <c>null</c> para qualquer falha, sem distinguir o motivo.
    /// </summary>
    public async Task<RefreshTokenOwner?> ValidateRefreshTokenAsync(string? refreshToken)
    {
        if (string.IsNullOrWhiteSpace(refreshToken))
            return null;

        var options = bearerOptions.Get(IdentityConstants.BearerScheme);
        var ticket = options.RefreshTokenProtector.Unprotect(refreshToken);
        if (ticket?.Properties.ExpiresUtc is not { } expiresUtc || clock.GetUtcNow() >= expiresUtc)
            return null;

        var user = await signInManager.ValidateSecurityStampAsync(ticket.Principal);
        if (user is not { IsActive: true })
            return null;
        var tenantId = Guid.TryParse(ticket.Principal.FindFirstValue(AppClaimTypes.TenantId), out var id) ? id : (Guid?)null;
        return new RefreshTokenOwner(user, tenantId);
    }
}
