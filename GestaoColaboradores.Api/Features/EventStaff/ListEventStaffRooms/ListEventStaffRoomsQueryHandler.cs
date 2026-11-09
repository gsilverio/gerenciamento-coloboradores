using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.ListEventStaffRooms;

/// <summary>Sala já informada em colaboradores do evento.</summary>
/// <param name="Room">Sala (grafia mais recente entre as equivalentes).</param>
/// <param name="StaffCount">Colaboradores alocados nela.</param>
public sealed record EventStaffRoomResponse(string Room, int StaffCount);

/// <summary>
/// Lista as salas distintas usadas no evento — sugestões no cadastro e opções do filtro.
/// A sala não é cadastro próprio: existe enquanto algum colaborador a utiliza.
/// </summary>
public sealed class ListEventStaffRoomsQueryHandler(AppDbContext dbContext)
{
    /// <summary>Retorna as salas em ordem natural ("101" &lt; "210" &lt; "1010").</summary>
    public async Task<Result<Page<EventStaffRoomResponse>>> HandleAsync(Guid eventId, PaginationRequest pagination, CancellationToken cancellationToken)
    {
        if (!await dbContext.Events.AnyAsync(e => e.Id == eventId, cancellationToken))
            return Result<Page<EventStaffRoomResponse>>.Failure(EventMessages.EventNotFound, 404);

        var page = await dbContext.EventStaffMembers.AsNoTracking()
            .Where(s => s.EventId == eventId && s.NormalizedRoom != null)
            .GroupBy(s => s.NormalizedRoom!)
            .OrderBy(g => g.Key.Length)
            .ThenBy(g => g.Key)
            .Select(g => new EventStaffRoomResponse(g.Max(s => s.Room)!, g.Count()))
            .ToPageAsync(pagination, cancellationToken);
        return Result<Page<EventStaffRoomResponse>>.Success(page);
    }
}
