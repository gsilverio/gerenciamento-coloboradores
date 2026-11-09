using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;

namespace GestaoColaboradores.Api.Features.Events.GetEvent;

/// <summary>Consulta um evento com os totais de salas e presença.</summary>
public sealed class GetEventQueryHandler(AppDbContext dbContext)
{
    /// <summary>Retorna o evento ou 404.</summary>
    public async Task<Result<EventResponse>> HandleAsync(Guid eventId, CancellationToken cancellationToken)
    {
        var response = await EventResponse.FindAsync(dbContext, eventId, cancellationToken);
        return response is null
            ? Result<EventResponse>.Failure(EventMessages.EventNotFound, 404)
            : Result<EventResponse>.Success(response);
    }
}
