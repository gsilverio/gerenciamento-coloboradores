using System.Text.Json.Serialization;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Features.TenantMembers.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.TenantMembers.UpdateTenantMember;

/// <summary>Papel e situação de um usuário na empresa.</summary>
/// <param name="Role">Papel: <c>Member</c>, <c>Admin</c> ou <c>Owner</c>.</param>
/// <param name="IsActive">Falso retira o acesso à empresa (o usuário continua acessando as demais em que tiver vínculo).</param>
/// <param name="ExpectedVersion">Versão observada pelo cliente.</param>
public sealed record UpdateTenantMemberRequest(
    [property: JsonConverter(typeof(StrictStringEnumConverter<TenantRole>))] TenantRole? Role,
    bool? IsActive,
    Guid ExpectedVersion);

/// <summary>
/// Altera papel e situação de um usuário da empresa ativa. Owner altera qualquer vínculo; Admin só ativa ou desativa
/// usuários Member, sem mudar papel (promover seria incluir Admin por outro caminho). A empresa mantém sempre um
/// Owner ativo (<see cref="TenantOwnerGuard"/>). Vale a partir da requisição seguinte do usuário alterado.
/// </summary>
public sealed class UpdateTenantMemberCommandHandler(
    AppDbContext dbContext, ITenantContext tenantContext, TenantOwnerGuard ownerGuard, TimeProvider clock,
    ILogger<UpdateTenantMemberCommandHandler> logger)
{
    internal const string StaleVersion = "O usuário foi alterado por outra pessoa. Recarregue e tente novamente.";

    /// <summary>Confere permissão, versão e a regra do último Owner, e grava.</summary>
    public async Task<Result<TenantMemberResponse>> HandleAsync(Guid membershipId, UpdateTenantMemberRequest request, CancellationToken cancellationToken)
    {
        if (request.Role is not { } role || request.IsActive is not { } isActive)
            return Result<TenantMemberResponse>.Failure("Informe o papel e a situação do usuário.", StatusCodes.Status400BadRequest);

        var tenantId = tenantContext.RequireTenantId();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var membership = await dbContext.TenantMemberships.SingleOrDefaultAsync(m => m.Id == membershipId, cancellationToken);
        if (membership is null)
            return Result<TenantMemberResponse>.Failure(TenantMemberMessages.NotFound, StatusCodes.Status404NotFound);
        if (tenantContext.Role is not TenantRole.Owner && (membership.Role is not TenantRole.Member || role is not TenantRole.Member))
            return Result<TenantMemberResponse>.Failure(TenantMemberMessages.AdminManagesOnlyMembers, StatusCodes.Status403Forbidden);
        if (membership.Version != request.ExpectedVersion)
            return Result<TenantMemberResponse>.Failure(StaleVersion, StatusCodes.Status409Conflict);

        var wasActiveOwner = membership.IsActiveOwner;
        if (!membership.Change(role, isActive, clock.GetUtcNow()))
            return Result<TenantMemberResponse>.Success((await TenantMemberResponse.FindAsync(dbContext, membershipId, cancellationToken))!);
        if (wasActiveOwner && !membership.IsActiveOwner
            && !await ownerGuard.HasAnotherActiveOwnerAsync(tenantId, membershipId, cancellationToken))
            return Result<TenantMemberResponse>.Failure(TenantOwnerGuard.LastOwner, StatusCodes.Status409Conflict);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<TenantMemberResponse>.Failure(StaleVersion, StatusCodes.Status409Conflict);
        }

        logger.LogInformation("Vínculo {MembershipId} do usuário {UserId} alterado para {Role}, ativo {IsActive}",
            membershipId, membership.UserId, role, isActive);
        return Result<TenantMemberResponse>.Success((await TenantMemberResponse.FindAsync(dbContext, membershipId, cancellationToken))!);
    }
}
