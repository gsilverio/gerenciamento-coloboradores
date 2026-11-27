using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.SetCollaboratorFavorite;

/// <summary>Marca ou desmarca um favorito.</summary>
/// <param name="IsFavorite">Favorito.</param>
public sealed record SetCollaboratorFavoriteRequest(bool IsFavorite);

/// <summary>
/// Marca ou desmarca a pessoa como favorita da empresa ativa. Idempotente: envia o estado desejado, por isso dispensa versão.
/// Vale para as próximas inscrições; as já feitas não mudam.
/// </summary>
public sealed class SetCollaboratorFavoriteCommandHandler(AppDbContext dbContext, TimeProvider clock, ILogger<SetCollaboratorFavoriteCommandHandler> logger)
{
    /// <summary>Aplica no vínculo com a empresa; pessoa sem vínculo retorna 404.</summary>
    public async Task<Result<Unit>> HandleAsync(Guid collaboratorId, SetCollaboratorFavoriteRequest request, CancellationToken cancellationToken)
    {
        var link = await dbContext.TenantCollaborators.SingleOrDefaultAsync(l => l.CollaboratorId == collaboratorId, cancellationToken);
        if (link is null)
            return Result<Unit>.Failure("Colaborador não encontrado na base.", 404);

        link.SetFavorite(request.IsFavorite, clock.GetUtcNow());
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<Unit>.Failure(EventMessages.StaleVersion, 409);
        }

        logger.LogInformation("Colaborador {CollaboratorId}: favorito = {IsFavorite}", collaboratorId, request.IsFavorite);
        return Result<Unit>.Success(Unit.Value);
    }
}
