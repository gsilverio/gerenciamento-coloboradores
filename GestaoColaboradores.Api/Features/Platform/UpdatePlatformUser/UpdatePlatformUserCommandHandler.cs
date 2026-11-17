using System.Security.Claims;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Platform.Shared;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Platform.UpdatePlatformUser;

/// <summary>Dados globais de um usuário.</summary>
/// <param name="DisplayName">Nome de exibição (vale em todas as empresas).</param>
/// <param name="IsActive">Falso bloqueia o acesso a todas as empresas e encerra as sessões.</param>
/// <param name="IsPlatformAdmin">Administrador da plataforma.</param>
/// <param name="ExpectedVersion">Versão observada pelo cliente (<c>version</c> da listagem).</param>
public sealed record UpdatePlatformUserRequest(string? DisplayName, bool? IsActive, bool? IsPlatformAdmin, string? ExpectedVersion);

/// <summary>
/// Altera nome, situação global e administração da plataforma de um usuário. Desativar revoga as sessões e não pode
/// deixar empresa ativa sem responsável; a plataforma mantém sempre um administrador ativo; ninguém desativa nem rebaixa
/// a si mesmo. O e-mail (identidade de login) não é alterado aqui.
/// </summary>
public sealed class UpdatePlatformUserCommandHandler(
    AppDbContext dbContext, UserManager<AppUser> userManager, TenantOwnerGuard ownerGuard, TimeProvider clock,
    ILogger<UpdatePlatformUserCommandHandler> logger)
{
    internal const string Self = "Você não pode desativar nem retirar a própria administração da plataforma.";
    internal const string LastPlatformAdmin = "A plataforma precisa de pelo menos um administrador ativo.";

    /// <summary>Confere versão e regras e grava numa transação.</summary>
    public async Task<Result<PlatformUserResponse>> HandleAsync(
        Guid userId, UpdatePlatformUserRequest request, ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        var displayName = request.DisplayName?.Trim();
        if (string.IsNullOrEmpty(displayName) || displayName.Length > AppUser.DisplayNameMaxLength)
            return Result<PlatformUserResponse>.Failure($"Informe o nome (até {AppUser.DisplayNameMaxLength} caracteres).", StatusCodes.Status400BadRequest);
        if (request.IsActive is not { } isActive || request.IsPlatformAdmin is not { } isPlatformAdmin)
            return Result<PlatformUserResponse>.Failure("Informe a situação e a administração da plataforma.", StatusCodes.Status400BadRequest);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return Result<PlatformUserResponse>.Failure(PlatformMessages.UserNotFound, StatusCodes.Status404NotFound);
        if (user.ConcurrencyStamp != request.ExpectedVersion)
            return Result<PlatformUserResponse>.Failure(PlatformMessages.StaleVersion, StatusCodes.Status409Conflict);

        var deactivating = user.IsActive && !isActive;
        var losesPlatformAdmin = user.IsPlatformAdmin && user.IsActive && !(isPlatformAdmin && isActive);
        if ((deactivating || losesPlatformAdmin) && userManager.GetUserId(principal) == user.Id.ToString())
            return Result<PlatformUserResponse>.Failure(Self, StatusCodes.Status400BadRequest);
        if (losesPlatformAdmin && !await HasAnotherActivePlatformAdminAsync(user.Id, cancellationToken))
            return Result<PlatformUserResponse>.Failure(LastPlatformAdmin, StatusCodes.Status409Conflict);
        if (deactivating && await ownerGuard.TenantsLosingLastOwnerAsync(user.Id, cancellationToken) is { Count: > 0 } tenants)
            return Result<PlatformUserResponse>.Failure(
                $"Este usuário é o único responsável ativo de: {string.Join(", ", tenants)}. Promova outro responsável antes de desativá-lo.",
                StatusCodes.Status409Conflict);

        user.Update(displayName, isActive);
        if (isPlatformAdmin)
            user.GrantPlatformAdmin();
        else
            user.RevokePlatformAdmin();
        // Desativar renova o security stamp: as sessões abertas deixam de renovar.
        var saved = deactivating ? await userManager.UpdateSecurityStampAsync(user) : await userManager.UpdateAsync(user);
        if (!saved.Succeeded)
        {
            return saved.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.ConcurrencyFailure))
                ? Result<PlatformUserResponse>.Failure(PlatformMessages.StaleVersion, StatusCodes.Status409Conflict)
                : saved.ToFailure<PlatformUserResponse>();
        }

        await transaction.CommitAsync(cancellationToken);
        logger.LogInformation("Usuário {UserId} alterado pela plataforma: ativo {IsActive}, administrador da plataforma {IsPlatformAdmin}",
            user.Id, isActive, isPlatformAdmin);
        var response = await PlatformUserResponse.BuildAsync(dbContext, [user], clock.GetUtcNow(), cancellationToken);
        return Result<PlatformUserResponse>.Success(response[0]);
    }

    /// <summary>
    /// Trava os administradores ativos da plataforma até o commit (dois administradores rebaixando um ao outro ao mesmo
    /// tempo são serializados) e confere se resta outro.
    /// </summary>
    private async Task<bool> HasAnotherActivePlatformAdminAsync(Guid userId, CancellationToken cancellationToken)
    {
        await dbContext.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "users" WHERE "IsPlatformAdmin" AND "IsActive" FOR UPDATE""", cancellationToken);
        return await dbContext.Users.AsNoTracking().AnyAsync(u => u.Id != userId && u.IsActive && u.IsPlatformAdmin, cancellationToken);
    }
}
