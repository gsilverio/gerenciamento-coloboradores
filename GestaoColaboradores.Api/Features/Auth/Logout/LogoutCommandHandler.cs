using System.Security.Claims;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace GestaoColaboradores.Api.Features.Auth.Logout;

/// <summary>
/// Encerra a sessão renovando o security stamp do usuário, o que revoga todos os seus refresh tokens
/// (todas as sessões abertas). Access tokens já emitidos expiram sozinhos em poucos minutos.
/// </summary>
public sealed class LogoutCommandHandler(AuthTokenService tokens, UserManager<AppUser> userManager, ILogger<LogoutCommandHandler> logger)
{
    /// <summary>Identifica o usuário pelo refresh token ou, na falta dele, pelo access token, e revoga as sessões.</summary>
    public async Task<Result<Unit>> HandleAsync(string? refreshToken, ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = (await tokens.ValidateRefreshTokenAsync(refreshToken))?.User
                   ?? (principal.Identity?.IsAuthenticated == true ? await userManager.GetUserAsync(principal) : null);
        if (user is not null)
        {
            await userManager.UpdateSecurityStampAsync(user);
            logger.LogInformation("Sessões do usuário {UserId} encerradas", user.Id);
        }

        return Result<Unit>.Success(Unit.Value);
    }
}
