using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Features.EventRooms.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventPositions.Shared;

/// <summary>Vagas sem sala do evento.</summary>
/// <param name="Positions">Vagas por função; preenchidas = pessoas com a função e sem sala.</param>
/// <param name="Version">Versão do evento, enviada de volta na alteração.</param>
public sealed record EventPositionsResponse(IReadOnlyList<RoomPositionResponse> Positions, Guid Version);

/// <summary>Monta a resposta das vagas sem sala.</summary>
public sealed class EventPositionsReader(AppDbContext dbContext)
{
    /// <summary>Vagas do evento, em ordem alfabética da função.</summary>
    public async Task<EventPositionsResponse> ReadAsync(Event entity, CancellationToken cancellationToken)
    {
        var positions = await (
                from position in dbContext.EventPositions.AsNoTracking()
                join role in dbContext.StaffRoles.AsNoTracking() on position.RoleId equals role.Id
                where position.EventId == entity.Id
                orderby role.NormalizedName, role.Id
                select new RoomPositionResponse(role.Id, role.Name, position.Quantity,
                    dbContext.EventStaffMembers.Count(s => s.EventId == entity.Id && s.RoleId == role.Id && s.NormalizedRoom == null)))
            .ToListAsync(cancellationToken);
        return new EventPositionsResponse(positions, entity.Version);
    }
}
