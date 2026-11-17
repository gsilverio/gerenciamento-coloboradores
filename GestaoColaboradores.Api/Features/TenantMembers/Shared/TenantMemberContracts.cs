using System.Linq.Expressions;
using System.Text.Json.Serialization;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.TenantMembers.Shared;

/// <summary>Inclusão de usuário em uma empresa.</summary>
/// <param name="Email">E-mail de acesso. Se já existir (acesso a outra empresa), só o vínculo é criado e a pessoa entra com a senha que já usa.</param>
/// <param name="DisplayName">Nome de exibição (usado quando o usuário é novo).</param>
/// <param name="InitialPassword">Senha inicial entregue ao usuário, com troca obrigatória no primeiro acesso (usada quando o usuário é novo).</param>
/// <param name="Role">Papel na empresa: <c>Member</c>, <c>Admin</c> ou <c>Owner</c>.</param>
public sealed record AddTenantMemberRequest(
    string? Email,
    string? DisplayName,
    string? InitialPassword,
    [property: JsonConverter(typeof(StrictStringEnumConverter<TenantRole>))] TenantRole? Role)
{
    /// <summary>Converte para os dados do provisionamento (papel obrigatório já conferido).</summary>
    internal NewTenantMember ToNewMember(TenantRole role) => new(Email, DisplayName, InitialPassword, role);
}

/// <summary>Usuário incluído na empresa.</summary>
/// <param name="MembershipId">Vínculo.</param>
/// <param name="UserId">Usuário.</param>
/// <param name="Email">E-mail de acesso.</param>
/// <param name="Role">Papel na empresa.</param>
public sealed record AddedTenantMemberResponse(Guid MembershipId, Guid UserId, string Email, string Role)
{
    internal static AddedTenantMemberResponse From(ProvisionedTenantMember member) =>
        new(member.MembershipId, member.UserId, member.Email, member.Role.ToString());
}

/// <summary>Usuário da empresa ativa. Não mostra vínculos com outras empresas.</summary>
/// <param name="MembershipId">Vínculo (identifica o usuário nas rotas de gestão da empresa).</param>
/// <param name="UserId">Usuário.</param>
/// <param name="Email">E-mail de acesso.</param>
/// <param name="DisplayName">Nome de exibição.</param>
/// <param name="Role">Papel: <c>Owner</c>, <c>Admin</c> ou <c>Member</c>.</param>
/// <param name="IsActive">Vínculo ativo.</param>
/// <param name="MustChangePassword">Ainda não trocou a senha inicial ou provisória.</param>
/// <param name="Version">Versão do vínculo, exigida na alteração (<c>expectedVersion</c>).</param>
/// <param name="CreatedAt">Inclusão na empresa (UTC).</param>
public sealed record TenantMemberResponse(
    Guid MembershipId, Guid UserId, string Email, string DisplayName, string Role, bool IsActive, bool MustChangePassword,
    Guid Version, DateTimeOffset CreatedAt)
{
    /// <summary>Vínculos da empresa ativa com o usuário (o filtro de tenant restringe os vínculos).</summary>
    internal static IQueryable<TenantMemberRow> Rows(AppDbContext dbContext) =>
        from membership in dbContext.TenantMemberships.AsNoTracking()
        join user in dbContext.Users.AsNoTracking() on membership.UserId equals user.Id
        select new TenantMemberRow { Membership = membership, User = user };

    /// <summary>Projeção para a resposta; o papel é convertido no cliente (ver <see cref="RoleName"/>).</summary>
    internal static readonly Expression<Func<TenantMemberRow, TenantMemberResponse>> Projection = row => new TenantMemberResponse(
        row.Membership.Id,
        row.User.Id,
        row.User.Email ?? string.Empty,
        row.User.DisplayName,
        RoleName(row.Membership.Role),
        row.Membership.IsActive,
        row.User.MustChangePassword,
        row.Membership.Version,
        row.Membership.CreatedAt);

    /// <summary>Usuário da empresa ativa pelo vínculo, ou <c>null</c> (inexistente ou de outra empresa).</summary>
    internal static Task<TenantMemberResponse?> FindAsync(AppDbContext dbContext, Guid membershipId, CancellationToken cancellationToken) =>
        Rows(dbContext).Where(row => row.Membership.Id == membershipId).Select(Projection).SingleOrDefaultAsync(cancellationToken);

    // Avaliado no cliente: ToString() de enum na consulta viraria o rótulo do ENUM do PostgreSQL ("owner").
    private static string RoleName(TenantRole role) => role.ToString();
}

/// <summary>Linha intermediária vínculo + usuário (classe, não record posicional, para o EF filtrar antes de projetar).</summary>
internal sealed class TenantMemberRow
{
    public required TenantMembership Membership { get; init; }

    public required AppUser User { get; init; }
}

/// <summary>Mensagens compartilhadas da gestão de usuários da empresa.</summary>
internal static class TenantMemberMessages
{
    public const string NotFound = "Usuário não encontrado nesta empresa.";
    public const string AdminManagesOnlyMembers = "Administradores só gerenciam usuários com papel Membro.";
}
