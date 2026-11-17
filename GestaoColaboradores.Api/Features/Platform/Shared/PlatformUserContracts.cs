using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Platform.Shared;

/// <summary>Vínculo de um usuário com uma empresa, visto pela plataforma.</summary>
/// <param name="MembershipId">Vínculo.</param>
/// <param name="TenantId">Empresa.</param>
/// <param name="TenantName">Nome da empresa.</param>
/// <param name="TenantIsActive">Empresa ativa.</param>
/// <param name="Role">Papel: <c>Owner</c>, <c>Admin</c> ou <c>Member</c>.</param>
/// <param name="IsActive">Vínculo ativo.</param>
/// <param name="Version">Versão do vínculo, exigida na alteração.</param>
public sealed record PlatformMembershipResponse(
    Guid MembershipId, Guid TenantId, string TenantName, bool TenantIsActive, string Role, bool IsActive, Guid Version);

/// <summary>Usuário com todos os vínculos (visão entre empresas, exclusiva da plataforma).</summary>
/// <param name="Id">Usuário.</param>
/// <param name="Email">E-mail de acesso.</param>
/// <param name="DisplayName">Nome de exibição (vale em todas as empresas).</param>
/// <param name="IsActive">Ativo: falso bloqueia o acesso a todas as empresas.</param>
/// <param name="IsPlatformAdmin">Administrador da plataforma.</param>
/// <param name="MustChangePassword">Ainda não trocou a senha inicial ou provisória.</param>
/// <param name="IsLockedOut">Bloqueado por tentativas de login (a redefinição de senha desbloqueia).</param>
/// <param name="Version">Versão do usuário, exigida na alteração (<c>expectedVersion</c>).</param>
/// <param name="CreatedAt">Cadastro (UTC).</param>
/// <param name="Memberships">Vínculos com empresas, em ordem de nome da empresa.</param>
public sealed record PlatformUserResponse(
    Guid Id, string Email, string DisplayName, bool IsActive, bool IsPlatformAdmin, bool MustChangePassword, bool IsLockedOut,
    string Version, DateTimeOffset CreatedAt, IReadOnlyList<PlatformMembershipResponse> Memberships)
{
    /// <summary>
    /// Monta as respostas de uma página de usuários com os vínculos em uma única consulta extra (sem N+1).
    /// Lê vínculos de todas as empresas: permitido em <c>Features/Platform/</c>.
    /// </summary>
    internal static async Task<IReadOnlyList<PlatformUserResponse>> BuildAsync(
        AppDbContext dbContext, IReadOnlyList<AppUser> users, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var ids = users.Select(user => user.Id).ToList();
        var rows = await (
                from membership in dbContext.TenantMemberships.AsNoTracking().IgnoreQueryFilters([AppDbContext.TenantFilter])
                join tenant in dbContext.Tenants.AsNoTracking() on membership.TenantId equals tenant.Id
                where ids.Contains(membership.UserId)
                orderby tenant.Name, tenant.Id
                select new { membership.UserId, membership.Id, TenantId = tenant.Id, TenantName = tenant.Name, TenantIsActive = tenant.IsActive,
                    membership.Role, membership.IsActive, membership.Version })
            .ToListAsync(cancellationToken);
        var byUser = rows.ToLookup(row => row.UserId);

        return users.Select(user => new PlatformUserResponse(
                user.Id,
                user.Email ?? string.Empty,
                user.DisplayName,
                user.IsActive,
                user.IsPlatformAdmin,
                user.MustChangePassword,
                user.LockoutEnd is { } lockoutEnd && lockoutEnd > now,
                user.ConcurrencyStamp ?? string.Empty,
                user.CreatedAt,
                byUser[user.Id]
                    .Select(row => new PlatformMembershipResponse(row.Id, row.TenantId, row.TenantName, row.TenantIsActive, RoleName(row.Role),
                        row.IsActive, row.Version))
                    .ToList()))
            .ToList();
    }

    // Convertido no cliente: ToString() de enum na consulta viraria o rótulo do ENUM do PostgreSQL ("owner").
    private static string RoleName(TenantRole role) => role.ToString();
}
