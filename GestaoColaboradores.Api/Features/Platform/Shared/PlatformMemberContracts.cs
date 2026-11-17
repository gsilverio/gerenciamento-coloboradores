using System.Text.Json.Serialization;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Platform.Shared;

/// <summary>Inclusão de usuário em uma empresa pela plataforma.</summary>
/// <param name="Email">E-mail de acesso. Se já existir, só o vínculo é criado e a pessoa entra com a senha que já usa.</param>
/// <param name="DisplayName">Nome de exibição (usuário novo).</param>
/// <param name="InitialPassword">Senha inicial com troca obrigatória (usuário novo).</param>
/// <param name="Role">Papel na empresa: <c>Member</c>, <c>Admin</c> ou <c>Owner</c>.</param>
public sealed record AddPlatformTenantMemberRequest(
    string? Email,
    string? DisplayName,
    string? InitialPassword,
    [property: JsonConverter(typeof(StrictStringEnumConverter<TenantRole>))] TenantRole? Role);

/// <summary>Usuário incluído na empresa.</summary>
/// <param name="MembershipId">Vínculo.</param>
/// <param name="UserId">Usuário.</param>
/// <param name="Email">E-mail de acesso.</param>
/// <param name="Role">Papel na empresa.</param>
public sealed record PlatformTenantMemberResponse(Guid MembershipId, Guid UserId, string Email, string Role)
{
    internal static PlatformTenantMemberResponse From(ProvisionedTenantMember member) =>
        new(member.MembershipId, member.UserId, member.Email, member.Role.ToString());
}
