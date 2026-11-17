using System.Text.Json.Serialization;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Platform.UpdatePlatformTenantMember;

/// <summary>Papel e situação de um vínculo, alterados pela plataforma.</summary>
/// <param name="Role">Papel: <c>Member</c>, <c>Admin</c> ou <c>Owner</c>.</param>
/// <param name="IsActive">Falso retira o acesso só a esta empresa.</param>
/// <param name="ExpectedVersion">Versão observada do vínculo.</param>
public sealed record UpdatePlatformTenantMemberRequest(
    [property: JsonConverter(typeof(StrictStringEnumConverter<TenantRole>))] TenantRole? Role,
    bool? IsActive,
    Guid ExpectedVersion);

/// <summary>
/// Suporte da plataforma: altera papel e situação de um vínculo em qualquer empresa (ex.: promover novo responsável
/// quando o único ficou indisponível), respeitando a regra do último responsável. Grava por liberação explícita, sem
/// dar à plataforma acesso aos dados da empresa.
/// </summary>
public sealed class UpdatePlatformTenantMemberCommandHandler(
    AppDbContext dbContext, TenantContext tenantContext, TenantOwnerGuard ownerGuard, TimeProvider clock,
    ILogger<UpdatePlatformTenantMemberCommandHandler> logger)
{
    /// <summary>Confere vínculo, versão e regra do último responsável, e grava.</summary>
    public async Task<Result<PlatformMembershipResponse>> HandleAsync(
        Guid tenantId, Guid membershipId, UpdatePlatformTenantMemberRequest request, CancellationToken cancellationToken)
    {
        if (request.Role is not { } role || request.IsActive is not { } isActive)
            return Result<PlatformMembershipResponse>.Failure("Informe o papel e a situação do usuário.", StatusCodes.Status400BadRequest);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        // Plataforma: vínculo de qualquer empresa, fora do filtro de tenant (permitido em Features/Platform).
        var membership = await dbContext.TenantMemberships.IgnoreQueryFilters([AppDbContext.TenantFilter])
            .SingleOrDefaultAsync(m => m.Id == membershipId && m.TenantId == tenantId, cancellationToken);
        if (membership is null)
            return Result<PlatformMembershipResponse>.Failure(PlatformMessages.MembershipNotFound, StatusCodes.Status404NotFound);
        if (membership.Version != request.ExpectedVersion)
            return Result<PlatformMembershipResponse>.Failure(PlatformMessages.StaleVersion, StatusCodes.Status409Conflict);

        var wasActiveOwner = membership.IsActiveOwner;
        if (membership.Change(role, isActive, clock.GetUtcNow()))
        {
            if (wasActiveOwner && !membership.IsActiveOwner && !await ownerGuard.HasAnotherActiveOwnerAsync(tenantId, membershipId, cancellationToken))
                return Result<PlatformMembershipResponse>.Failure(TenantOwnerGuard.LastOwner, StatusCodes.Status409Conflict);

            using (tenantContext.AllowPlatformWrites(tenantId))
            {
                try
                {
                    await dbContext.SaveChangesAsync(cancellationToken);
                }
                catch (DbUpdateConcurrencyException)
                {
                    return Result<PlatformMembershipResponse>.Failure(PlatformMessages.StaleVersion, StatusCodes.Status409Conflict);
                }
            }

            await transaction.CommitAsync(cancellationToken);
            logger.LogInformation("Vínculo {MembershipId} do tenant {TenantId} alterado pela plataforma para {Role}, ativo {IsActive}",
                membershipId, tenantId, role, isActive);
        }

        var tenant = await dbContext.Tenants.AsNoTracking().SingleAsync(t => t.Id == tenantId, cancellationToken);
        return Result<PlatformMembershipResponse>.Success(new PlatformMembershipResponse(
            membership.Id, tenant.Id, tenant.Name, tenant.IsActive, membership.Role.ToString(), membership.IsActive, membership.Version));
    }
}
