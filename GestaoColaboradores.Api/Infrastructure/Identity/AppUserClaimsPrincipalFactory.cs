using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GestaoColaboradores.Api.Infrastructure.Identity;

/// <summary>Claims próprias da aplicação gravadas nos tokens.</summary>
public static class AppClaimTypes
{
    /// <summary>Presente (valor <c>true</c>) enquanto o usuário precisa trocar a senha inicial.</summary>
    public const string MustChangePassword = "gc:must_change_password";
}

/// <summary>Acrescenta ao principal padrão do Identity a marca de troca de senha pendente.</summary>
internal sealed class AppUserClaimsPrincipalFactory(UserManager<AppUser> userManager, IOptions<IdentityOptions> options)
    : UserClaimsPrincipalFactory<AppUser>(userManager, options)
{
    protected override async Task<ClaimsIdentity> GenerateClaimsAsync(AppUser user)
    {
        var identity = await base.GenerateClaimsAsync(user);
        if (user.MustChangePassword)
            identity.AddClaim(new Claim(AppClaimTypes.MustChangePassword, "true"));
        return identity;
    }
}
