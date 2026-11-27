using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Features.EventRooms.Shared;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventRooms.ListEventRooms;

/// <summary>Filtro das salas.</summary>
/// <param name="Search">Trecho do número da sala (sem diferenciar acentos/caixa).</param>
public sealed record ListEventRoomsQuery(string? Search);

/// <summary>Lista as salas cadastradas do evento, com vagas e pessoas.</summary>
public sealed class ListEventRoomsQueryHandler(AppDbContext dbContext, EventRoomReader reader)
{
    /// <summary>Retorna a página em ordem natural do número ("101" &lt; "210" &lt; "1010") ou 404.</summary>
    public async Task<Result<Page<EventRoomResponse>>> HandleAsync(Guid eventId, ListEventRoomsQuery query, PaginationRequest pagination, CancellationToken cancellationToken)
    {
        if (!await dbContext.Events.AnyAsync(e => e.Id == eventId, cancellationToken))
            return Result<Page<EventRoomResponse>>.Failure(EventMessages.EventNotFound, 404);

        var rooms = dbContext.EventRooms.AsNoTracking().Include(r => r.Positions).Where(r => r.EventId == eventId);
        if (SearchText.CollapseSpacesOrNull(query.Search) is { } search)
        {
            var term = SearchText.Normalize(search);
            rooms = rooms.Where(r => r.NormalizedNumber.Contains(term));
        }

        var page = await rooms
            .OrderBy(r => r.NormalizedNumber.Length).ThenBy(r => r.NormalizedNumber).ThenBy(r => r.Id)
            .ToPageAsync(pagination, cancellationToken);
        var items = await reader.ReadAsync(eventId, page.Items, cancellationToken);
        return Result<Page<EventRoomResponse>>.Success(new Page<EventRoomResponse>(items, page.PageNumber, page.PageSize, page.TotalCount));
    }
}
