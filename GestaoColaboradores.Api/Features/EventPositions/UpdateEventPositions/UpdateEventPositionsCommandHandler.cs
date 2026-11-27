using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Features.EventPositions.Shared;
using GestaoColaboradores.Api.Features.EventRooms.Shared;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventPositions.UpdateEventPositions;

/// <summary>Vagas sem sala do evento (lista completa: função ausente é retirada).</summary>
/// <param name="Positions">Vagas por função.</param>
/// <param name="ExpectedVersion">Versão do evento observada pelo cliente.</param>
public sealed record UpdateEventPositionsRequest(IReadOnlyList<RoomPositionInput>? Positions, Guid ExpectedVersion);

/// <summary>Define as vagas do evento que não pertencem a salas.</summary>
public sealed class UpdateEventPositionsCommandHandler(
    AppDbContext dbContext, ITenantContext tenantContext, EventPositionsReader reader, TimeProvider clock, ILogger<UpdateEventPositionsCommandHandler> logger)
{
    /// <summary>Substitui a lista respeitando a versão esperada.</summary>
    public async Task<Result<EventPositionsResponse>> HandleAsync(Guid eventId, UpdateEventPositionsRequest request, CancellationToken cancellationToken)
    {
        var inputs = request.Positions ?? [];
        var roleIds = inputs.Select(p => p.RoleId).Distinct().ToList();
        if (roleIds.Count != inputs.Count)
            return Result<EventPositionsResponse>.Failure("Função repetida nas vagas. Aumente a quantidade em vez de repetir.", 400);

        var entity = await dbContext.Events.SingleOrDefaultAsync(e => e.Id == eventId, cancellationToken);
        if (entity is null)
            return Result<EventPositionsResponse>.Failure(EventMessages.EventNotFound, 404);
        if (entity.Version != request.ExpectedVersion)
            return Result<EventPositionsResponse>.Failure(EventMessages.StaleVersion, 409);
        if (await dbContext.StaffRoles.CountAsync(r => roleIds.Contains(r.Id), cancellationToken) != roleIds.Count)
            return Result<EventPositionsResponse>.Failure("Função não encontrada. Cadastre-a em Funções.", 400);

        var current = await dbContext.EventPositions.Where(p => p.EventId == eventId).ToListAsync(cancellationToken);
        dbContext.EventPositions.RemoveRange(current.Where(p => !roleIds.Contains(p.RoleId)));
        foreach (var input in inputs)
        {
            if (current.Find(p => p.RoleId == input.RoleId) is { } existing)
            {
                var changed = existing.ChangeQuantity(input.Quantity);
                if (!changed.IsSuccess)
                    return Result<EventPositionsResponse>.Failure(changed.ErrorMessage!, changed.ErrorStatusCode);
                continue;
            }

            var created = EventPosition.Create(tenantContext.RequireTenantId(), eventId, input.RoleId, input.Quantity);
            if (!created.IsSuccess)
                return Result<EventPositionsResponse>.Failure(created.ErrorMessage!, created.ErrorStatusCode);
            dbContext.EventPositions.Add(created.Value);
        }

        entity.PositionsChanged(clock.GetUtcNow());
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException || exception.IsUniqueConstraintViolation())
        {
            return Result<EventPositionsResponse>.Failure(EventMessages.StaleVersion, 409);
        }

        logger.LogInformation("Vagas sem sala do evento {EventId} alteradas: {Count} funções", eventId, inputs.Count);
        return Result<EventPositionsResponse>.Success(await reader.ReadAsync(entity, cancellationToken));
    }
}
