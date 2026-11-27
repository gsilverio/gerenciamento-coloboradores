using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.EventRegistration.Shared;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRegistration.UpdateEventRegistration;

/// <summary>Libera ou encerra as inscrições.</summary>
/// <param name="Enabled">Inscrições liberadas.</param>
/// <param name="ExpectedVersion">Versão do evento observada pelo cliente.</param>
public sealed record UpdateEventRegistrationRequest(bool Enabled, Guid ExpectedVersion);

/// <summary>Libera ou encerra as inscrições pelo link do evento.</summary>
public sealed class UpdateEventRegistrationCommandHandler(AppDbContext dbContext, TimeProvider clock, ILogger<UpdateEventRegistrationCommandHandler> logger)
{
    /// <summary>Aplica a alteração respeitando a versão esperada.</summary>
    public async Task<Result<EventRegistrationLinkResponse>> HandleAsync(
        Guid eventId, UpdateEventRegistrationRequest request, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Events.SingleOrDefaultAsync(e => e.Id == eventId, cancellationToken);
        if (entity is null)
            return Result<EventRegistrationLinkResponse>.Failure(EventMessages.EventNotFound, 404);
        if (entity.Version != request.ExpectedVersion)
            return Result<EventRegistrationLinkResponse>.Failure(EventMessages.StaleVersion, 409);

        var now = clock.GetUtcNow();
        entity.SetRegistrationsEnabled(request.Enabled, now);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<EventRegistrationLinkResponse>.Failure(EventMessages.StaleVersion, 409);
        }

        logger.LogInformation("Inscrições do evento {EventId} alteradas: liberadas = {Enabled}", eventId, request.Enabled);
        return Result<EventRegistrationLinkResponse>.Success(EventRegistrationLinkResponse.From(entity, now));
    }
}
