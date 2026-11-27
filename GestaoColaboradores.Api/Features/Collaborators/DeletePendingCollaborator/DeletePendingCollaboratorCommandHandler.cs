using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.DeletePendingCollaborator;

/// <summary>Remove um cadastro pendente importado por engano. Cadastros concluídos não são excluídos por aqui.</summary>
public sealed class DeletePendingCollaboratorCommandHandler(AppDbContext dbContext, ILogger<DeletePendingCollaboratorCommandHandler> logger)
{
    /// <summary>Remove ou retorna 404 (inclusive se a pessoa já concluiu o cadastro). Alocações em eventos não mudam.</summary>
    public async Task<Result<Unit>> HandleAsync(Guid pendingId, CancellationToken cancellationToken)
    {
        var removed = await dbContext.PendingCollaborators.Where(p => p.Id == pendingId).ExecuteDeleteAsync(cancellationToken);
        if (removed == 0)
            return Result<Unit>.Failure("Cadastro pendente não encontrado. Atualize a lista.", 404);
        logger.LogInformation("Cadastro pendente {PendingId} removido da base", pendingId);
        return Result<Unit>.Success(Unit.Value);
    }
}
