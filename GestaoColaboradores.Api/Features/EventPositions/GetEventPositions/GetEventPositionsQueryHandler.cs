using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.EventPositions.Shared;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventPositions.GetEventPositions;

/// <summary>Consulta as vagas sem sala do evento.</summary>
public sealed class GetEventPositionsQueryHandler(AppDbContext dbContext, EventPositionsReader reader)
{
    /// <summary>Retorna as vagas ou 404.</summary>
    public async Task<Result<EventPositionsResponse>> HandleAsync(Guid eventId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Events.AsNoTracking().SingleOrDefaultAsync(e => e.Id == eventId, cancellationToken);
        return entity is null
            ? Result<EventPositionsResponse>.Failure(EventMessages.EventNotFound, 404)
            : Result<EventPositionsResponse>.Success(await reader.ReadAsync(entity, cancellationToken));
    }
}
