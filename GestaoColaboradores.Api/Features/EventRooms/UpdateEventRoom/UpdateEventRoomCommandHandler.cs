using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.EventRooms.Shared;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRooms.UpdateEventRoom;

/// <summary>Alteração de sala.</summary>
/// <param name="Room">Dados da sala.</param>
/// <param name="ExpectedVersion">Versão observada pelo cliente.</param>
public sealed record UpdateEventRoomRequest(EventRoomInput? Room, Guid ExpectedVersion);

/// <summary>Altera a sala. Se o número mudar, as pessoas da sala acompanham, na mesma transação.</summary>
public sealed class UpdateEventRoomCommandHandler(AppDbContext dbContext, EventRoomWriter writer, EventRoomReader reader, TimeProvider clock, ILogger<UpdateEventRoomCommandHandler> logger)
{
    /// <summary>Aplica a alteração respeitando a versão esperada.</summary>
    public async Task<Result<EventRoomResponse>> HandleAsync(Guid eventId, Guid roomId, UpdateEventRoomRequest request, CancellationToken cancellationToken)
    {
        if (request.Room is null)
            return Result<EventRoomResponse>.Failure("Informe os dados da sala.", 400);
        var room = await dbContext.EventRooms.Include(r => r.Positions).SingleOrDefaultAsync(r => r.EventId == eventId && r.Id == roomId, cancellationToken);
        if (room is null)
            return Result<EventRoomResponse>.Failure(EventRoomWriter.NotFound, 404);
        if (room.Version != request.ExpectedVersion)
            return Result<EventRoomResponse>.Failure(EventMessages.StaleVersion, 409);
        var data = await writer.ToDataAsync([request.Room], cancellationToken);
        if (!data.IsSuccess)
            return Result<EventRoomResponse>.Failure(data.ErrorMessage!, data.ErrorStatusCode);

        var now = clock.GetUtcNow();
        var (previousNumber, previousKey) = (room.Number, room.NormalizedNumber);
        var updated = room.Update(data.Value[0], now);
        if (!updated.IsSuccess)
            return Result<EventRoomResponse>.Failure(updated.ErrorMessage!, updated.ErrorStatusCode);
        if (await dbContext.EventRooms.AnyAsync(r => r.EventId == eventId && r.Id != roomId && r.NormalizedNumber == room.NormalizedNumber, cancellationToken))
            return Result<EventRoomResponse>.Failure(EventRoomWriter.DuplicateNumber, 409);

        if (room.Number != previousNumber)
        {
            var people = await dbContext.EventStaffMembers.Where(s => s.EventId == eventId && s.NormalizedRoom == previousKey).ToListAsync(cancellationToken);
            people.ForEach(person => person.FollowRoomNumber(room.Number, now));
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<EventRoomResponse>.Failure(EventMessages.StaleVersion, 409);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            return Result<EventRoomResponse>.Failure(EventRoomWriter.DuplicateNumber, 409);
        }

        logger.LogInformation("Sala {RoomId} do evento {EventId} alterada", roomId, eventId);
        return Result<EventRoomResponse>.Success(await reader.ReadAsync(room, cancellationToken));
    }
}
