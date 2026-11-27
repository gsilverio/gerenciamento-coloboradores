using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.EventRooms.Shared;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRooms.CreateEventRoomsFromStaff;

/// <summary>Resultado do cadastro das salas digitadas.</summary>
/// <param name="Created">Salas criadas.</param>
public sealed record CreateEventRoomsFromStaffResponse(int Created);

/// <summary>Cadastra, com as vagas padrão, as salas já digitadas nas pessoas do evento que ainda não existem.</summary>
public sealed class CreateEventRoomsFromStaffCommandHandler(AppDbContext dbContext, EventRoomWriter writer, ILogger<CreateEventRoomsFromStaffCommandHandler> logger)
{
    /// <summary>Cria as salas que faltam e devolve a quantidade.</summary>
    public async Task<Result<CreateEventRoomsFromStaffResponse>> HandleAsync(Guid eventId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Events.AnyAsync(e => e.Id == eventId, cancellationToken))
            return Result<CreateEventRoomsFromStaffResponse>.Failure(EventMessages.EventNotFound, 404);

        var inputs = await dbContext.EventStaffMembers.AsNoTracking()
            .Where(s => s.EventId == eventId && s.NormalizedRoom != null
                && !dbContext.EventRooms.Any(r => r.EventId == eventId && r.NormalizedNumber == s.NormalizedRoom))
            .GroupBy(s => s.NormalizedRoom)
            .Select(g => g.Max(s => s.Room))
            .ToListAsync(cancellationToken);
        if (inputs.Count == 0)
            return Result<CreateEventRoomsFromStaffResponse>.Success(new CreateEventRoomsFromStaffResponse(0));

        var added = await writer.AddAsync(eventId, inputs.Select(number => new EventRoomInput(number, null, null, null, null, null, null)).ToList(), cancellationToken);
        if (!added.IsSuccess)
            return Result<CreateEventRoomsFromStaffResponse>.Failure(added.ErrorMessage!, added.ErrorStatusCode);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            return Result<CreateEventRoomsFromStaffResponse>.Failure("Outra pessoa cadastrou uma destas salas agora. Tente novamente.", 409);
        }

        logger.LogInformation("{Created} salas digitadas cadastradas no evento {EventId}", added.Value.Count, eventId);
        return Result<CreateEventRoomsFromStaffResponse>.Success(new CreateEventRoomsFromStaffResponse(added.Value.Count));
    }
}
