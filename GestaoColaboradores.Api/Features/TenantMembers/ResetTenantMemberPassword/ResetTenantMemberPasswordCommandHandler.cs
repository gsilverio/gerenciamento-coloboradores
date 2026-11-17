using System.Security.Claims;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Tenants;
using GestaoColaboradores.Api.Features.TenantMembers.Shared;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.TenantMembers.ResetTenantMemberPassword;

/// <summary>Senha provisória definida pela gestão da empresa.</summary>
/// <param name="TemporaryPassword">Senha entregue ao usuário, com troca obrigatória no próximo acesso.</param>
public sealed record ResetTenantMemberPasswordRequest(string? TemporaryPassword);

/// <summary>
/// Redefine a senha de um usuário da empresa ativa (sem e-mail de recuperação: a senha provisória é entregue por fora).
/// A senha vale para todas as empresas, então só é redefinida aqui se o usuário pertence exclusivamente a esta e não é
/// administrador da plataforma; nos demais casos, só o próprio usuário ou a plataforma. Owner redefine de qualquer
/// papel; Admin só de Member. A própria senha segue pela troca de senha. Revoga as sessões do usuário (security stamp)
/// e desbloqueia o login.
/// </summary>
public sealed class ResetTenantMemberPasswordCommandHandler(
    AppDbContext dbContext, ITenantContext tenantContext, TenantAccess tenantAccess, UserManager<AppUser> userManager,
    ILogger<ResetTenantMemberPasswordCommandHandler> logger)
{
    internal const string NotExclusive = "A senha deste usuário só pode ser redefinida pelo administrador da plataforma.";
    internal const string OwnPassword = "Para alterar a própria senha, use a troca de senha.";

    /// <summary>Confere permissão e exclusividade, valida a senha e grava.</summary>
    public async Task<Result<Unit>> HandleAsync(
        Guid membershipId, ResetTenantMemberPasswordRequest request, ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.TemporaryPassword) || request.TemporaryPassword.Length > PasswordPolicy.MaximumLength)
            return Result<Unit>.Failure($"Informe a senha provisória (até {PasswordPolicy.MaximumLength} caracteres).", StatusCodes.Status400BadRequest);

        var tenantId = tenantContext.RequireTenantId();
        var membership = await dbContext.TenantMemberships.AsNoTracking()
            .Where(m => m.Id == membershipId)
            .Select(m => new { m.UserId, m.Role })
            .SingleOrDefaultAsync(cancellationToken);
        if (membership is null)
            return Result<Unit>.Failure(TenantMemberMessages.NotFound, StatusCodes.Status404NotFound);
        if (tenantContext.Role is not TenantRole.Owner && membership.Role is not TenantRole.Member)
            return Result<Unit>.Failure(TenantMemberMessages.AdminManagesOnlyMembers, StatusCodes.Status403Forbidden);
        if (userManager.GetUserId(principal) == membership.UserId.ToString())
            return Result<Unit>.Failure(OwnPassword, StatusCodes.Status400BadRequest);
        if (!await tenantAccess.IsExclusiveToTenantAsync(membership.UserId, tenantId, cancellationToken))
            return Result<Unit>.Failure(NotExclusive, StatusCodes.Status403Forbidden);

        var user = await userManager.FindByIdAsync(membership.UserId.ToString());
        if (user is null)
            return Result<Unit>.Failure(TenantMemberMessages.NotFound, StatusCodes.Status404NotFound);
        var saved = await userManager.ResetToTemporaryPasswordAsync(user, request.TemporaryPassword);
        if (!saved.Succeeded)
            return saved.ToFailure<Unit>();

        logger.LogInformation("Senha do usuário {UserId} redefinida pela gestão do tenant {TenantId}", user.Id, tenantId);
        return Result<Unit>.Success(Unit.Value);
    }
}
