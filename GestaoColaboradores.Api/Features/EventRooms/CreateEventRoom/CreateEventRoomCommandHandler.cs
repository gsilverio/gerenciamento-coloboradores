using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.EventRooms.Shared;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRooms.CreateEventRoom;

/// <summary>Cadastra uma sala no evento.</summary>
public sealed class CreateEventRoomCommandHandler(AppDbContext dbContext, EventRoomWriter writer, EventRoomReader reader, ILogger<CreateEventRoomCommandHandler> logger)
{
    /// <summary>Valida e grava; número repetido no evento retorna 409.</summary>
    public async Task<Result<EventRoomResponse>> HandleAsync(Guid eventId, EventRoomInput request, CancellationToken cancellationToken)
    {
        if (!await dbContext.Events.AnyAsync(e => e.Id == eventId, cancellationToken))
            return Result<EventRoomResponse>.Failure(EventMessages.EventNotFound, 404);
        var added = await writer.AddAsync(eventId, [request], cancellationToken);
        if (!added.IsSuccess)
            return Result<EventRoomResponse>.Failure(added.ErrorMessage!, added.ErrorStatusCode);

        var room = added.Value[0];
        if (await dbContext.EventRooms.AnyAsync(r => r.EventId == eventId && r.NormalizedNumber == room.NormalizedNumber, cancellationToken))
            return Result<EventRoomResponse>.Failure(EventRoomWriter.DuplicateNumber, 409);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            return Result<EventRoomResponse>.Failure(EventRoomWriter.DuplicateNumber, 409);
        }

        logger.LogInformation("Sala {RoomId} cadastrada no evento {EventId}", room.Id, eventId);
        return Result<EventRoomResponse>.Success(await reader.ReadAsync(room, cancellationToken));
    }
}
