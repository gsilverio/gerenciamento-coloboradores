using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.EventRooms.Shared;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRooms.DeleteEventRoom;

/// <summary>Exclui a sala e suas vagas. As pessoas continuam no evento, com o número digitado sinalizado como não cadastrado.</summary>
public sealed class DeleteEventRoomCommandHandler(AppDbContext dbContext, ILogger<DeleteEventRoomCommandHandler> logger)
{
    /// <summary>Remove a sala ou retorna 404.</summary>
    public async Task<Result<Unit>> HandleAsync(Guid eventId, Guid roomId, CancellationToken cancellationToken)
    {
        var room = await dbContext.EventRooms.Include(r => r.Positions).SingleOrDefaultAsync(r => r.EventId == eventId && r.Id == roomId, cancellationToken);
        if (room is null)
            return Result<Unit>.Failure(EventRoomWriter.NotFound, 404);
        dbContext.EventRooms.Remove(room);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<Unit>.Failure(EventMessages.StaleVersion, 409);
        }

        logger.LogInformation("Sala {RoomId} do evento {EventId} excluída", roomId, eventId);
        return Result<Unit>.Success(Unit.Value);
    }
}
