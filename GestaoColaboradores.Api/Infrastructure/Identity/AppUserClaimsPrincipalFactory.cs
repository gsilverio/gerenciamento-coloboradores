using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace GestaoColaboradores.Api.Infrastructure.Identity;

/// <summary>Claims próprias da aplicação gravadas nos tokens.</summary>
public static class AppClaimTypes
{
    /// <summary>Presente (valor <c>true</c>) enquanto o usuário precisa trocar a senha inicial.</summary>
    public const string MustChangePassword = "gc:must_change_password";

    /// <summary>
    /// Tenant ativo da sessão. Só identifica a escolha: a cada requisição o servidor confere no banco se o vínculo
    /// e o tenant continuam ativos e lê dali o papel.
    /// </summary>
    public const string TenantId = "gc:tenant_id";

    /// <summary>Papel no tenant ativo (<c>Owner</c>, <c>Admin</c>, <c>Member</c>). Informativo para o cliente: o servidor confere no banco.</summary>
    public const string TenantRole = "gc:tenant_role";

    /// <summary>Presente (valor <c>true</c>) para administrador da plataforma. Informativo: o servidor confere no banco.</summary>
    public const string PlatformAdmin = "gc:platform_admin";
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
        if (user.IsPlatformAdmin)
            identity.AddClaim(new Claim(AppClaimTypes.PlatformAdmin, "true"));
        return identity;
    }
}
