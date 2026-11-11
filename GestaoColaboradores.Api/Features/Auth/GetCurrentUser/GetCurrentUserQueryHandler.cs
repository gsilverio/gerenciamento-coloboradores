using System.Security.Claims;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Auth.Shared;
using GestaoColaboradores.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace GestaoColaboradores.Api.Features.Auth.GetCurrentUser;

/// <summary>Usuário da sessão atual.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Email">E-mail de acesso.</param>
/// <param name="DisplayName">Nome de exibição.</param>
/// <param name="MustChangePassword">Quando verdadeiro, o cliente deve levar à troca de senha (o servidor bloqueia as demais rotas).</param>
public sealed record CurrentUserResponse(Guid Id, string Email, string DisplayName, bool MustChangePassword);

/// <summary>Consulta os dados atuais do usuário autenticado (não apenas as claims do token).</summary>
public sealed class GetCurrentUserQueryHandler(UserManager<AppUser> userManager)
{
    /// <summary>Devolve o usuário ou 401 se ele não existir mais ou estiver inativo.</summary>
    public async Task<Result<CurrentUserResponse>> HandleAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.GetUserAsync(principal);
        if (user is not { IsActive: true })
            return Result<CurrentUserResponse>.Failure(AuthMessages.SessionExpired, StatusCodes.Status401Unauthorized);

        return Result<CurrentUserResponse>.Success(new CurrentUserResponse(user.Id, user.Email ?? string.Empty, user.DisplayName, user.MustChangePassword));
    }
}
