using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Events.UpdateEvent;

/// <summary>Dados para alterar um evento.</summary>
/// <param name="Name">Nome.</param>
/// <param name="Date">Data.</param>
/// <param name="Location">Local.</param>
/// <param name="ExpectedVersion">Versão observada pelo cliente.</param>
public sealed record UpdateEventRequest(string? Name, DateOnly Date, string? Location, Guid ExpectedVersion);

/// <summary>Altera os dados de um evento.</summary>
public sealed class UpdateEventCommandHandler(AppDbContext dbContext, TimeProvider clock, ILogger<UpdateEventCommandHandler> logger)
{
    /// <summary>Aplica a alteração respeitando a versão esperada.</summary>
    public async Task<Result<EventResponse>> HandleAsync(Guid eventId, UpdateEventRequest request, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Events.SingleOrDefaultAsync(e => e.Id == eventId, cancellationToken);
        if (entity is null)
            return Result<EventResponse>.Failure(EventMessages.EventNotFound, 404);
        if (entity.Version != request.ExpectedVersion)
            return Result<EventResponse>.Failure(EventMessages.StaleVersion, 409);

        var updated = entity.Update(request.Name, request.Date, request.Location, clock.GetUtcNow());
        if (!updated.IsSuccess)
            return Result<EventResponse>.Failure(updated.ErrorMessage!, updated.ErrorStatusCode);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<EventResponse>.Failure(EventMessages.StaleVersion, 409);
        }

        logger.LogInformation("Evento {EventId} alterado", eventId);
        var response = await EventResponse.FindAsync(dbContext, eventId, cancellationToken);
        return Result<EventResponse>.Success(response!);
    }
}
