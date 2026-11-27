using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Features.EventRooms.Shared;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Events.CreateEvent;

/// <summary>Dados para cadastrar um evento.</summary>
/// <param name="Name">Nome (ex.: "ENEM 2026 – Bloco B UNIFANAP").</param>
/// <param name="Date">Data de realização.</param>
/// <param name="Location">Local (opcional).</param>
/// <param name="Rooms">Salas a cadastrar junto (opcional).</param>
public sealed record CreateEventRequest(string? Name, DateOnly Date, string? Location, IReadOnlyList<EventRoomInput>? Rooms = null);

/// <summary>Cadastra um evento e, opcionalmente, suas salas, na mesma transação.</summary>
public sealed class CreateEventCommandHandler(AppDbContext dbContext, EventRoomWriter roomWriter, ITenantContext tenantContext, TimeProvider clock, ILogger<CreateEventCommandHandler> logger)
{
    /// <summary>Valida e persiste o evento.</summary>
    public async Task<Result<EventResponse>> HandleAsync(CreateEventRequest request, CancellationToken cancellationToken)
    {
        var created = Event.Create(tenantContext.RequireTenantId(), request.Name, request.Date, request.Location, clock.GetUtcNow());
        if (!created.IsSuccess)
            return Result<EventResponse>.Failure(created.ErrorMessage!, created.ErrorStatusCode);

        var entity = created.Value;
        IReadOnlyList<EventRoom> rooms = [];
        if (request.Rooms is { Count: > 0 })
        {
            var added = await roomWriter.AddAsync(entity.Id, request.Rooms, cancellationToken);
            if (!added.IsSuccess)
                return Result<EventResponse>.Failure(added.ErrorMessage!, added.ErrorStatusCode);
            rooms = added.Value;
        }

        dbContext.Events.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Evento {EventId} cadastrado com {RoomCount} salas", entity.Id, rooms.Count);

        return Result<EventResponse>.Success(new EventResponse(
            entity.Id, entity.Name, entity.Date, entity.Location, entity.Version, rooms.Count, rooms.Sum(r => r.Participants ?? 0), 0, 0, 0, 0, 0, 0));
    }
}
