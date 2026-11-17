using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Auth.Shared;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Auth.RefreshSession;

/// <summary>Pedido opcional de renovação.</summary>
/// <param name="TenantId">
/// Tenant em que a sessão (aba) estava. Cada aba guarda o seu em memória e o envia aqui, porque o cookie de renovação
/// é compartilhado entre abas e guarda só o último tenant escolhido.
/// </param>
public sealed record RefreshSessionRequest(Guid? TenantId);

/// <summary>
/// Renova a sessão a partir do refresh token do cookie: emite novo access token e substitui o refresh token.
/// Recusa token expirado, revogado (security stamp alterado por logout, troca de senha ou desativação) ou de usuário inativo.
/// O tenant pedido (ou o do token) é reconferido; sem acesso a ele, a sessão continua sem tenant.
/// </summary>
public sealed class RefreshSessionCommandHandler(AuthTokenService tokens, TenantAccess tenantAccess, ILogger<RefreshSessionCommandHandler> logger)
{
    /// <summary>Valida o refresh token recebido e emite um novo par.</summary>
    public async Task<Result<IssuedTokens>> HandleAsync(string? refreshToken, RefreshSessionRequest? request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var owner = await tokens.ValidateRefreshTokenAsync(refreshToken);
        if (owner is null)
        {
            logger.LogInformation("Renovação de sessão recusada");
            return Result<IssuedTokens>.Failure(AuthMessages.SessionExpired, StatusCodes.Status401Unauthorized);
        }

        var tenantId = await tenantAccess.ChooseForSessionAsync(owner.User.Id, request?.TenantId ?? owner.TenantId, cancellationToken);
        return Result<IssuedTokens>.Success(await tokens.IssueAsync(owner.User, tenantId));
    }
}
