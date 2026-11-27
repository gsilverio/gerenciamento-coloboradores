using System.Security.Claims;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Tutorials;
using GestaoColaboradores.Api.Features.Auth.Shared;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Auth.CompleteTutorial;

/// <summary>Registra que o próprio usuário já viu um tutorial. Repetir não muda nada (mantém o primeiro registro).</summary>
public sealed class CompleteTutorialCommandHandler(UserManager<AppUser> userManager, AppDbContext dbContext, TimeProvider timeProvider)
{
    /// <summary>Grava o tutorial para o usuário autenticado.</summary>
    public async Task<Result<Unit>> HandleAsync(Tutorial tutorial, ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        // O binding de rota também aceita números fora do enum.
        if (!Enum.IsDefined(tutorial))
            return Result<Unit>.Failure("Tutorial inválido.", StatusCodes.Status400BadRequest);

        var user = await userManager.GetUserAsync(principal);
        if (user is not { IsActive: true })
            return Result<Unit>.Failure(AuthMessages.SessionExpired, StatusCodes.Status401Unauthorized);

        var alreadySeen = await dbContext.UserTutorials.AsNoTracking()
            .AnyAsync(seen => seen.UserId == user.Id && seen.Tutorial == tutorial, cancellationToken);
        if (alreadySeen)
            return Result<Unit>.Success(Unit.Value);

        dbContext.UserTutorials.Add(UserTutorial.Create(user.Id, tutorial, timeProvider.GetUtcNow()));
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            // Outra aba registrou o mesmo tutorial ao mesmo tempo: o resultado desejado já está gravado.
        }

        return Result<Unit>.Success(Unit.Value);
    }
}
