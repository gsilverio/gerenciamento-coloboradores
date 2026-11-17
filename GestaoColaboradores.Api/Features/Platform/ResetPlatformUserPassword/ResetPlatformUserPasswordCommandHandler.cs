using System.Security.Claims;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace GestaoColaboradores.Api.Features.Platform.ResetPlatformUserPassword;

/// <summary>Senha provisória definida pela plataforma.</summary>
/// <param name="TemporaryPassword">Senha entregue ao usuário, com troca obrigatória no próximo acesso.</param>
public sealed record ResetPlatformUserPasswordRequest(string? TemporaryPassword);

/// <summary>
/// Suporte da plataforma: redefine a senha de qualquer usuário, inclusive de quem acessa várias empresas (caso que a
/// gestão da empresa não pode atender). Revoga as sessões e desbloqueia o login. A própria senha segue pela troca de senha.
/// </summary>
public sealed class ResetPlatformUserPasswordCommandHandler(UserManager<AppUser> userManager, ILogger<ResetPlatformUserPasswordCommandHandler> logger)
{
    internal const string OwnPassword = "Para alterar a própria senha, use a troca de senha.";

    /// <summary>Valida e grava a senha provisória.</summary>
    public async Task<Result<Unit>> HandleAsync(Guid userId, ResetPlatformUserPasswordRequest request, ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.TemporaryPassword) || request.TemporaryPassword.Length > PasswordPolicy.MaximumLength)
            return Result<Unit>.Failure($"Informe a senha provisória (até {PasswordPolicy.MaximumLength} caracteres).", StatusCodes.Status400BadRequest);
        if (userManager.GetUserId(principal) == userId.ToString())
            return Result<Unit>.Failure(OwnPassword, StatusCodes.Status400BadRequest);

        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return Result<Unit>.Failure(PlatformMessages.UserNotFound, StatusCodes.Status404NotFound);

        var saved = await userManager.ResetToTemporaryPasswordAsync(user, request.TemporaryPassword);
        if (!saved.Succeeded)
            return saved.ToFailure<Unit>();

        logger.LogInformation("Senha do usuário {UserId} redefinida pela plataforma", user.Id);
        return Result<Unit>.Success(Unit.Value);
    }
}
