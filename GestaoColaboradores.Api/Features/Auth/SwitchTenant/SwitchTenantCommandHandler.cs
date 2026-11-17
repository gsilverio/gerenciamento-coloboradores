using System.Security.Claims;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Auth.Shared;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;

namespace GestaoColaboradores.Api.Features.Auth.SwitchTenant;

/// <summary>Tenant escolhido para a sessão.</summary>
/// <param name="TenantId">Tenant em que o usuário tem vínculo ativo.</param>
public sealed record SwitchTenantRequest(Guid? TenantId);

/// <summary>
/// Troca o tenant ativo da sessão: confere o vínculo ativo e emite novo par de tokens no tenant escolhido.
/// Tenant sem acesso (inexistente, sem vínculo ou inativo) recebe a mesma resposta 403, sem revelar o motivo.
/// </summary>
public sealed class SwitchTenantCommandHandler(
    UserManager<AppUser> userManager, AuthTokenService tokens, TenantAccess tenantAccess, ILogger<SwitchTenantCommandHandler> logger)
{
    internal const string NoAccess = "Você não tem acesso a esta empresa.";

    /// <summary>Valida o acesso e emite os tokens.</summary>
    public async Task<Result<IssuedTokens>> HandleAsync(SwitchTenantRequest request, ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        if (request.TenantId is not { } tenantId || tenantId == Guid.Empty)
            return Result<IssuedTokens>.Failure("Informe a empresa.", StatusCodes.Status400BadRequest);

        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.GetUserAsync(principal);
        if (user is not { IsActive: true })
            return Result<IssuedTokens>.Failure(AuthMessages.SessionExpired, StatusCodes.Status401Unauthorized);

        if (await tenantAccess.FindRoleAsync(user.Id, tenantId, cancellationToken) is not { } role)
        {
            logger.LogWarning("Troca de tenant recusada para o usuário {UserId}", user.Id);
            return Result<IssuedTokens>.Failure(NoAccess, StatusCodes.Status403Forbidden);
        }

        logger.LogInformation("Usuário {UserId} entrou no tenant {TenantId}", user.Id, tenantId);
        return Result<IssuedTokens>.Success(await tokens.IssueAsync(user, new SessionTenant(tenantId, role)));
    }
}
