using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Features.TenantMembers.Shared;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.TenantMembers.AddTenantMember;

/// <summary>
/// Inclui um usuário na empresa ativa. Owner inclui qualquer papel; Admin inclui apenas <c>Member</c>.
/// Nunca inclui em outra empresa: o tenant vem da sessão.
/// </summary>
public sealed class AddTenantMemberCommandHandler(ITenantContext tenantContext, TenantMemberProvisioning provisioning)
{
    internal const string AdminCanOnlyAddMembers = "Administradores só incluem usuários com papel Membro.";

    /// <summary>Confere o papel pedido contra o papel de quem inclui e grava.</summary>
    public async Task<Result<AddedTenantMemberResponse>> HandleAsync(AddTenantMemberRequest request, CancellationToken cancellationToken)
    {
        if (request.Role is not { } role)
            return Result<AddedTenantMemberResponse>.Failure("Informe o papel do usuário.", StatusCodes.Status400BadRequest);
        if (tenantContext.Role is not TenantRole.Owner && role is not TenantRole.Member)
            return Result<AddedTenantMemberResponse>.Failure(AdminCanOnlyAddMembers, StatusCodes.Status403Forbidden);

        var added = await provisioning.AddAsync(tenantContext.RequireTenantId(), request.ToNewMember(role), cancellationToken);
        return added.IsSuccess
            ? Result<AddedTenantMemberResponse>.Success(AddedTenantMemberResponse.From(added.Value))
            : Result<AddedTenantMemberResponse>.Failure(added.ErrorMessage!, added.ErrorStatusCode);
    }
}
