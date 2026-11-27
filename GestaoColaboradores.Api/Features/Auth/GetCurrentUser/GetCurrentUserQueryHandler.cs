using System.Security.Claims;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Auth.Shared;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Auth.GetCurrentUser;

/// <summary>Tenant acessível ao usuário.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Name">Nome da empresa.</param>
/// <param name="Slug">Identificador público (link do "Trabalhe Conosco").</param>
/// <param name="Role">Papel do usuário: <c>Owner</c>, <c>Admin</c> ou <c>Member</c>.</param>
public sealed record UserTenantResponse(Guid Id, string Name, string Slug, string Role);

/// <summary>Usuário da sessão atual.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Email">E-mail de acesso.</param>
/// <param name="DisplayName">Nome de exibição.</param>
/// <param name="MustChangePassword">Enquanto verdadeiro, só é possível trocar a senha, consultar a sessão e sair.</param>
/// <param name="IsPlatformAdmin">Administrador da plataforma.</param>
/// <param name="ActiveTenant">Tenant ativo da sessão; <c>null</c> quando é preciso escolher um.</param>
/// <param name="Tenants">Tenants que o usuário acessa (vínculo e tenant ativos).</param>
/// <param name="CompletedTutorials">Tutoriais já concluídos ou dispensados, que não abrem mais sozinhos.</param>
public sealed record CurrentUserResponse(
    Guid Id,
    string Email,
    string DisplayName,
    bool MustChangePassword,
    bool IsPlatformAdmin,
    UserTenantResponse? ActiveTenant,
    IReadOnlyList<UserTenantResponse> Tenants,
    IReadOnlyList<string> CompletedTutorials);

/// <summary>Consulta o usuário autenticado, o tenant ativo e os tenants que ele acessa.</summary>
public sealed class GetCurrentUserQueryHandler(
    UserManager<AppUser> userManager, AppDbContext dbContext, TenantAccess tenantAccess, ITenantContext tenantContext)
{
    /// <summary>Devolve o usuário ou 401 se ele não existir mais ou estiver inativo.</summary>
    public async Task<Result<CurrentUserResponse>> HandleAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = await userManager.GetUserAsync(principal);
        if (user is not { IsActive: true })
            return Result<CurrentUserResponse>.Failure(AuthMessages.SessionExpired, StatusCodes.Status401Unauthorized);

        var tenants = (await tenantAccess.ListAsync(user.Id, cancellationToken))
            .Select(tenant => new UserTenantResponse(tenant.Id, tenant.Name, tenant.Slug, tenant.Role.ToString()))
            .ToList();
        var active = tenants.SingleOrDefault(tenant => tenant.Id == tenantContext.TenantId);
        var tutorials = await dbContext.UserTutorials.AsNoTracking()
            .Where(seen => seen.UserId == user.Id)
            .OrderBy(seen => seen.Tutorial)
            .Select(seen => seen.Tutorial)
            .ToListAsync(cancellationToken);
        return Result<CurrentUserResponse>.Success(new CurrentUserResponse(
            user.Id, user.Email ?? string.Empty, user.DisplayName, user.MustChangePassword, user.IsPlatformAdmin, active, tenants,
            tutorials.Select(tutorial => tutorial.ToString()).ToList()));
    }
}
