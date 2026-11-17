using Microsoft.AspNetCore.Identity;

namespace GestaoColaboradores.Api.Infrastructure.Identity;

/// <summary>Senha provisória definida por quem administra (gestão da empresa ou plataforma).</summary>
public static class TemporaryPasswordExtensions
{
    /// <summary>
    /// Valida a senha pelas regras do Identity e grava numa única atualização: hash novo, troca obrigatória no próximo
    /// acesso, desbloqueio do login e security stamp novo (revoga as sessões do usuário).
    /// </summary>
    public static async Task<IdentityResult> ResetToTemporaryPasswordAsync(this UserManager<AppUser> userManager, AppUser user, string temporaryPassword)
    {
        var errors = new List<IdentityError>();
        foreach (var validator in userManager.PasswordValidators)
            errors.AddRange((await validator.ValidateAsync(userManager, user, temporaryPassword)).Errors);
        if (errors.Count > 0)
            return IdentityResult.Failed([.. errors]);

        user.ResetToTemporaryPassword(userManager.PasswordHasher.HashPassword(user, temporaryPassword));
        return await userManager.UpdateSecurityStampAsync(user);
    }
}
