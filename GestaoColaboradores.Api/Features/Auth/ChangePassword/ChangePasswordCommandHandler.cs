using System.Security.Claims;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Auth.Shared;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;

namespace GestaoColaboradores.Api.Features.Auth.ChangePassword;

/// <summary>Troca da própria senha.</summary>
/// <param name="CurrentPassword">Senha atual (ou a inicial recebida do desenvolvedor).</param>
/// <param name="NewPassword">Nova senha: mínimo de 12 caracteres, sem senhas comuns nem e-mail/nome.</param>
public sealed record ChangePasswordRequest(string? CurrentPassword, string? NewPassword);

/// <summary>
/// Troca a senha do usuário autenticado e conclui a troca obrigatória do primeiro acesso.
/// O Identity renova o security stamp, revogando as demais sessões; esta sessão recebe tokens novos, no mesmo tenant.
/// </summary>
public sealed class ChangePasswordCommandHandler(
    UserManager<AppUser> userManager, AuthTokenService tokens, TenantAccess tenantAccess, ILogger<ChangePasswordCommandHandler> logger)
{
    /// <summary>Valida a senha atual e as regras da nova senha.</summary>
    public async Task<Result<IssuedTokens>> HandleAsync(ChangePasswordRequest request, ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.CurrentPassword) || string.IsNullOrEmpty(request.NewPassword))
            return Result<IssuedTokens>.Failure("Informe a senha atual e a nova senha.", StatusCodes.Status400BadRequest);
        if (request.NewPassword.Length > PasswordPolicy.MaximumLength || request.CurrentPassword.Length > PasswordPolicy.MaximumLength)
            return Result<IssuedTokens>.Failure($"A senha deve ter no máximo {PasswordPolicy.MaximumLength} caracteres.", StatusCodes.Status400BadRequest);
        if (request.NewPassword == request.CurrentPassword)
            return Result<IssuedTokens>.Failure("A nova senha deve ser diferente da atual.", StatusCodes.Status400BadRequest);

        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.GetUserAsync(principal);
        if (user is not { IsActive: true })
            return Result<IssuedTokens>.Failure(AuthMessages.SessionExpired, StatusCodes.Status401Unauthorized);

        // Gravado junto com a nova senha na mesma atualização; se a troca falhar, nada é persistido.
        user.CompletePasswordChange();
        var changed = await userManager.ChangePasswordAsync(user, request.CurrentPassword, request.NewPassword);
        if (!changed.Succeeded)
        {
            logger.LogWarning("Troca de senha recusada para o usuário {UserId}", user.Id);
            return changed.ToFailure<IssuedTokens>();
        }

        var currentTenant = Guid.TryParse(principal.FindFirstValue(AppClaimTypes.TenantId), out var tenant) ? tenant : (Guid?)null;
        var tenantId = await tenantAccess.ChooseForSessionAsync(user.Id, currentTenant, cancellationToken);
        logger.LogInformation("Senha do usuário {UserId} alterada", user.Id);
        return Result<IssuedTokens>.Success(await tokens.IssueAsync(user, tenantId));
    }
}
