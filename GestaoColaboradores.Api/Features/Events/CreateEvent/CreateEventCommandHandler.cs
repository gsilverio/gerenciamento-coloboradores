using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Events.CreateEvent;

/// <summary>Dados para cadastrar um evento.</summary>
/// <param name="Name">Nome (ex.: "ENEM 2026 – Bloco B UNIFANAP").</param>
/// <param name="Date">Data de realização.</param>
/// <param name="Location">Local (opcional).</param>
public sealed record CreateEventRequest(string? Name, DateOnly Date, string? Location);

/// <summary>Cadastra um evento.</summary>
public sealed class CreateEventCommandHandler(AppDbContext dbContext, ITenantContext tenantContext, TimeProvider clock, ILogger<CreateEventCommandHandler> logger)
{
    /// <summary>Valida e persiste o evento.</summary>
    public async Task<Result<EventResponse>> HandleAsync(CreateEventRequest request, CancellationToken cancellationToken)
    {
        var created = Event.Create(tenantContext.RequireTenantId(), request.Name, request.Date, request.Location, clock.GetUtcNow());
        if (!created.IsSuccess)
            return Result<EventResponse>.Failure(created.ErrorMessage!, created.ErrorStatusCode);

        var entity = created.Value;
        dbContext.Events.Add(entity);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Evento {EventId} cadastrado", entity.Id);

        return Result<EventResponse>.Success(new EventResponse(entity.Id, entity.Name, entity.Date, entity.Location, entity.Version, 0, 0, 0, 0, 0, 0, 0));
    }
}
