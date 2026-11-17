using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Platform.AddPlatformTenantMember;

/// <summary>
/// Suporte da plataforma: inclui usuário com qualquer papel em qualquer empresa (ex.: novo Owner para uma empresa existente).
/// O administrador da plataforma grava o vínculo por liberação explícita, sem passar a ter acesso aos dados da empresa.
/// </summary>
public sealed class AddPlatformTenantMemberCommandHandler(AppDbContext dbContext, TenantContext tenantContext, TenantMemberProvisioning provisioning)
{
    /// <summary>Confere a empresa e grava.</summary>
    public async Task<Result<PlatformTenantMemberResponse>> HandleAsync(Guid tenantId, AddPlatformTenantMemberRequest request, CancellationToken cancellationToken)
    {
        if (request.Role is not { } role)
            return Result<PlatformTenantMemberResponse>.Failure("Informe o papel do usuário.", StatusCodes.Status400BadRequest);
        if (!await dbContext.Tenants.AnyAsync(t => t.Id == tenantId, cancellationToken))
            return Result<PlatformTenantMemberResponse>.Failure(PlatformMessages.TenantNotFound, StatusCodes.Status404NotFound);

        using (tenantContext.AllowPlatformWrites(tenantId))
        {
            var added = await provisioning.AddAsync(tenantId, new NewTenantMember(request.Email, request.DisplayName, request.InitialPassword, role), cancellationToken);
            return added.IsSuccess
                ? Result<PlatformTenantMemberResponse>.Success(PlatformTenantMemberResponse.From(added.Value))
                : Result<PlatformTenantMemberResponse>.Failure(added.ErrorMessage!, added.ErrorStatusCode);
        }
    }
}
