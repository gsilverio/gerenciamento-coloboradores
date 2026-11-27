using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Events.DeleteEvent;

/// <summary>Exclui um evento vazio (cadastro feito por engano). Eventos com colaboradores não são excluídos.</summary>
public sealed class DeleteEventCommandHandler(AppDbContext dbContext, ILogger<DeleteEventCommandHandler> logger)
{
    /// <summary>Remove o evento se não houver colaboradores alocados.</summary>
    public async Task<Result<Unit>> HandleAsync(Guid eventId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Events.SingleOrDefaultAsync(e => e.Id == eventId, cancellationToken);
        if (entity is null)
            return Result<Unit>.Failure(EventMessages.EventNotFound, 404);
        if (await dbContext.EventStaffMembers.AnyAsync(s => s.EventId == eventId, cancellationToken))
            return Result<Unit>.Failure("O evento possui colaboradores alocados. Remova-os antes de excluir o evento.", 409);

        // Salas sem ninguém não têm histórico: saem junto com o evento.
        dbContext.EventRooms.RemoveRange(await dbContext.EventRooms.Include(r => r.Positions).Where(r => r.EventId == eventId).ToListAsync(cancellationToken));
        dbContext.EventPositions.RemoveRange(await dbContext.EventPositions.Where(p => p.EventId == eventId).ToListAsync(cancellationToken));
        await dbContext.EventRoomHistory.Where(h => h.EventId == eventId).ExecuteDeleteAsync(cancellationToken);
        dbContext.Events.Remove(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Evento {EventId} excluído", eventId);
        return Result<Unit>.Success(Unit.Value);
    }
}
