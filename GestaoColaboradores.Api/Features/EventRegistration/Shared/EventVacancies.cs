using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRegistration.Shared;

/// <summary>Vaga aberta encontrada.</summary>
/// <param name="RoleId">Função.</param>
/// <param name="Room">Número da sala, ou nulo para vaga sem sala.</param>
public sealed record EventVacancy(Guid RoleId, string? Room);

/// <summary>Procura vagas abertas do evento por ordem de preferência de função.</summary>
public sealed class EventVacancies(AppDbContext dbContext)
{
    /// <summary>
    /// Primeira função com vaga: dentro dela, a primeira sala (em ordem do número) com vaga e, por fim, as vagas sem sala.
    /// Função sem vaga definida no evento não recebe ninguém. Exige o evento travado (<see cref="EventLock"/>).
    /// </summary>
    public async Task<EventVacancy?> FindAsync(Guid eventId, IReadOnlyList<Guid> rankedRoles, CancellationToken cancellationToken)
    {
        foreach (var roleId in rankedRoles)
        {
            var staff = dbContext.EventStaffMembers.AsNoTracking().Where(s => s.EventId == eventId && s.RoleId == roleId);
            var room = await (
                    from position in dbContext.EventRoomPositions.AsNoTracking()
                    join r in dbContext.EventRooms.AsNoTracking() on position.RoomId equals r.Id
                    where r.EventId == eventId && position.RoleId == roleId
                        && staff.Count(s => s.NormalizedRoom == r.NormalizedNumber) < position.Quantity
                    orderby r.NormalizedNumber.Length, r.NormalizedNumber
                    select r.Number)
                .FirstOrDefaultAsync(cancellationToken);
            if (room is not null)
                return new EventVacancy(roleId, room);

            if (await dbContext.EventPositions.AsNoTracking().AnyAsync(
                    p => p.EventId == eventId && p.RoleId == roleId && staff.Count(s => s.NormalizedRoom == null) < p.Quantity, cancellationToken))
                return new EventVacancy(roleId, null);
        }

        return null;
    }
}
