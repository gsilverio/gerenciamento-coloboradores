using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRooms.Shared;

/// <summary>Monta as respostas de salas com vagas e pessoas, em consultas únicas por página (sem N+1).</summary>
public sealed class EventRoomReader(AppDbContext dbContext)
{
    /// <summary>Monta as respostas na ordem recebida; as salas devem ter as vagas carregadas.</summary>
    public async Task<IReadOnlyList<EventRoomResponse>> ReadAsync(Guid eventId, IReadOnlyList<EventRoom> rooms, CancellationToken cancellationToken)
    {
        var numbers = rooms.Select(r => r.NormalizedNumber).ToList();
        var roles = await dbContext.StaffRoles.AsNoTracking().ToDictionaryAsync(r => r.Id, r => r.Name, cancellationToken);
        var staff = (await dbContext.EventStaffMembers.AsNoTracking()
                .Where(s => s.EventId == eventId && s.NormalizedRoom != null && numbers.Contains(s.NormalizedRoom))
                .OrderBy(s => s.NormalizedName).ThenBy(s => s.Id)
                .Select(s => new { s.Id, s.FullName, s.RoleId, s.NormalizedRoom })
                .ToListAsync(cancellationToken))
            .ToLookup(s => s.NormalizedRoom);

        return rooms.Select(room =>
        {
            var people = staff[room.NormalizedNumber]
                .Select(s => new RoomStaffResponse(s.Id, s.FullName, s.RoleId, RoleName(s.RoleId)))
                .ToList();
            var positions = room.Positions
                .Select(p => new RoomPositionResponse(p.RoleId, RoleName(p.RoleId) ?? string.Empty, p.Quantity, people.Count(s => s.RoleId == p.RoleId)))
                .OrderBy(p => p.RoleName, StringComparer.CurrentCultureIgnoreCase)
                .ToList();
            return new EventRoomResponse(room.Id, room.Number, room.Participants, room.Block, room.Floor, room.ServiceType.ToString(),
                room.Notes, room.Version, positions, people);
        }).ToList();

        string? RoleName(Guid? id) => id is { } roleId && roles.TryGetValue(roleId, out var name) ? name : null;
    }

    /// <summary>Monta a resposta de uma sala.</summary>
    public async Task<EventRoomResponse> ReadAsync(EventRoom room, CancellationToken cancellationToken) =>
        (await ReadAsync(room.EventId, [room], cancellationToken))[0];
}
