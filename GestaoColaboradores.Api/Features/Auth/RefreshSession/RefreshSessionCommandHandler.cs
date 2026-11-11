using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Auth.Shared;
using GestaoColaboradores.Api.Infrastructure.Identity;

namespace GestaoColaboradores.Api.Features.Auth.RefreshSession;

/// <summary>
/// Renova a sessão a partir do refresh token do cookie: emite novo access token e substitui o refresh token.
/// Recusa token expirado, revogado (security stamp alterado por logout, troca de senha ou desativação) ou de usuário inativo.
/// </summary>
public sealed class RefreshSessionCommandHandler(AuthTokenService tokens, ILogger<RefreshSessionCommandHandler> logger)
{
    /// <summary>Valida o refresh token recebido e emite um novo par.</summary>
    public async Task<Result<IssuedTokens>> HandleAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await tokens.ValidateRefreshTokenAsync(refreshToken);
        if (user is null)
        {
            logger.LogInformation("Renovação de sessão recusada");
            return Result<IssuedTokens>.Failure(AuthMessages.SessionExpired, StatusCodes.Status401Unauthorized);
        }

        return Result<IssuedTokens>.Success(await tokens.IssueAsync(user));
    }
}
