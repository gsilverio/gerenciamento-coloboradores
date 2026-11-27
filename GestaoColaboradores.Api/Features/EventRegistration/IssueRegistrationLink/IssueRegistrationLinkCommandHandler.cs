using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.EventRegistration.Shared;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRegistration.IssueRegistrationLink;

/// <summary>Gera ou renova o link.</summary>
/// <param name="KeepCode">Verdadeiro renova o prazo do link atual; falso gera outro e invalida o anterior.</param>
/// <param name="ExpectedVersion">Versão do evento observada pelo cliente.</param>
public sealed record IssueRegistrationLinkRequest(bool KeepCode, Guid ExpectedVersion);

/// <summary>Gera um link de inscrição novo ou renova o prazo do atual.</summary>
public sealed class IssueRegistrationLinkCommandHandler(AppDbContext dbContext, TimeProvider clock, ILogger<IssueRegistrationLinkCommandHandler> logger)
{
    /// <summary>Aplica respeitando a versão esperada. O código nunca vai para o log.</summary>
    public async Task<Result<EventRegistrationLinkResponse>> HandleAsync(Guid eventId, IssueRegistrationLinkRequest request, CancellationToken cancellationToken)
    {
        var entity = await dbContext.Events.SingleOrDefaultAsync(e => e.Id == eventId, cancellationToken);
        if (entity is null)
            return Result<EventRegistrationLinkResponse>.Failure(EventMessages.EventNotFound, 404);
        if (entity.Version != request.ExpectedVersion)
            return Result<EventRegistrationLinkResponse>.Failure(EventMessages.StaleVersion, 409);

        var now = clock.GetUtcNow();
        var issued = entity.IssueRegistrationLink(request.KeepCode, now);
        if (!issued.IsSuccess)
            return Result<EventRegistrationLinkResponse>.Failure(issued.ErrorMessage!, issued.ErrorStatusCode);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<EventRegistrationLinkResponse>.Failure(EventMessages.StaleVersion, 409);
        }

        logger.LogInformation("Link de inscrição do evento {EventId}: renovado = {Renewed}, vale até {ExpiresAt}", eventId, request.KeepCode, entity.RegistrationExpiresAt);
        return Result<EventRegistrationLinkResponse>.Success(EventRegistrationLinkResponse.From(entity, now));
    }
}
