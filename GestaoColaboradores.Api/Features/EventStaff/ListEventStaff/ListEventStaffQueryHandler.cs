using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.ListEventStaff;

/// <summary>Filtros da listagem de colaboradores do evento.</summary>
/// <param name="Search">Trecho do nome (sem diferenciar acentos/caixa) ou CPF completo.</param>
/// <param name="RoleId">Função.</param>
/// <param name="Room">Sala (comparação sem diferenciar acentos/caixa).</param>
/// <param name="WithoutRoom">Somente colaboradores sem sala.</param>
/// <param name="Attendance">Presença.</param>
public sealed record ListEventStaffQuery(string? Search, Guid? RoleId, string? Room, bool? WithoutRoom, AttendanceStatus? Attendance);

/// <summary>Lista os colaboradores do evento ordenados por sala, função e nome (sem sala por último).</summary>
public sealed class ListEventStaffQueryHandler(AppDbContext dbContext)
{
    /// <summary>Retorna a página filtrada ou 404 se o evento não existir.</summary>
    public async Task<Result<Page<EventStaffMemberResponse>>> HandleAsync(Guid eventId, ListEventStaffQuery query, PaginationRequest pagination, CancellationToken cancellationToken)
    {
        if (query.Attendance is { } attendance && !Enum.IsDefined(attendance))
            return Result<Page<EventStaffMemberResponse>>.Failure("Presença inválida.", 400);
        if (!await dbContext.Events.AnyAsync(e => e.Id == eventId, cancellationToken))
            return Result<Page<EventStaffMemberResponse>>.Failure(EventMessages.EventNotFound, 404);

        var staff = dbContext.EventStaffMembers.AsNoTracking().Where(s => s.EventId == eventId);
        if (query.RoleId is not null)
            staff = staff.Where(s => s.RoleId == query.RoleId);
        if (query.WithoutRoom == true)
            staff = staff.Where(s => s.NormalizedRoom == null);
        else if (EventStaffMember.NormalizeRoom(query.Room) is { } room)
            staff = staff.Where(s => s.NormalizedRoom == room);
        if (query.Attendance is not null)
            staff = staff.Where(s => s.Attendance == query.Attendance);
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var cpf = Cpf.Create(query.Search);
            if (cpf.IsSuccess)
            {
                var value = cpf.Value;
                staff = staff.Where(s => s.Cpf == value);
            }
            else
            {
                var term = SearchText.Normalize(query.Search);
                staff = staff.Where(s => s.NormalizedName.Contains(term));
            }
        }

        // Salas por tamanho e depois texto ("101" < "210" < "1010"); sem sala por último.
        var ordered = EventStaffMemberResponse.Join(staff, dbContext.StaffRoles.AsNoTracking())
            .OrderBy(row => row.Member.NormalizedRoom == null)
            .ThenBy(row => row.Member.NormalizedRoom == null ? 0 : row.Member.NormalizedRoom.Length)
            .ThenBy(row => row.Member.NormalizedRoom)
            .ThenBy(row => row.Role.NormalizedName)
            .ThenBy(row => row.Member.NormalizedName)
            .ThenBy(row => row.Member.Id);
        var page = await EventStaffMemberResponse.Project(ordered).ToPageAsync(pagination, cancellationToken);
        return Result<Page<EventStaffMemberResponse>>.Success(page);
    }
}
