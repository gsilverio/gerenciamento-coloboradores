using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.EventRegistration.Shared;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRegistration.GetEventRegistration;

/// <summary>Consulta o link de inscrição de um evento da empresa ativa.</summary>
public sealed class GetEventRegistrationQueryHandler(AppDbContext dbContext, TimeProvider clock)
{
    /// <summary>Retorna o link ou 404.</summary>
    public async Task<Result<EventRegistrationLinkResponse>> HandleAsync(Guid eventId, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Events.AsNoTracking().SingleOrDefaultAsync(e => e.Id == eventId, cancellationToken);
        return entity is null
            ? Result<EventRegistrationLinkResponse>.Failure(EventMessages.EventNotFound, 404)
            : Result<EventRegistrationLinkResponse>.Success(EventRegistrationLinkResponse.From(entity, clock.GetUtcNow()));
    }
}
