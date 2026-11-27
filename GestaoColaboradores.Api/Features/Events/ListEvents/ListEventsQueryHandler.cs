using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Events.ListEvents;

/// <summary>Filtros da listagem de eventos.</summary>
/// <param name="Search">Trecho do nome (sem diferenciar acentos/caixa).</param>
public sealed record ListEventsQuery(string? Search);

/// <summary>Lista eventos do mais recente para o mais antigo.</summary>
public sealed class ListEventsQueryHandler(AppDbContext dbContext)
{
    /// <summary>Retorna a página solicitada com os totais de cada evento.</summary>
    public async Task<Result<Page<EventResponse>>> HandleAsync(ListEventsQuery query, PaginationRequest pagination, CancellationToken cancellationToken)
    {
        var events = dbContext.Events.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = SearchText.Normalize(query.Search);
            events = events.Where(e => e.NormalizedName.Contains(term));
        }

        var ordered = events.OrderByDescending(e => e.Date).ThenByDescending(e => e.Id);
        var page = await EventResponse
            .Project(ordered, dbContext.EventStaffMembers.AsNoTracking(), dbContext.EventRooms.AsNoTracking())
            .ToPageAsync(pagination, cancellationToken);
        return Result<Page<EventResponse>>.Success(page);
    }
}
