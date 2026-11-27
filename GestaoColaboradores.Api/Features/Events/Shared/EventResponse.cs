using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Events.Shared;

/// <summary>Dados do evento com totais de salas e presença.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Name">Nome.</param>
/// <param name="Date">Data (YYYY-MM-DD).</param>
/// <param name="Location">Local.</param>
/// <param name="Version">Versão atual, enviada de volta em edições.</param>
/// <param name="RoomCount">Salas cadastradas; sem nenhuma cadastrada, salas distintas digitadas nos colaboradores.</param>
/// <param name="ParticipantCount">Soma dos participantes das salas cadastradas.</param>
/// <param name="StaffCount">Quantidade de colaboradores alocados.</param>
/// <param name="PresentCount">Colaboradores presentes.</param>
/// <param name="AbsentCount">Colaboradores ausentes.</param>
/// <param name="PendingCount">Colaboradores sem presença registrada.</param>
/// <param name="AllocatedCount">Colaboradores com alocação confirmada.</param>
/// <param name="WithoutRoleCount">Colaboradores sem função atribuída (pré-cadastros).</param>
public sealed record EventResponse(
    Guid Id,
    string Name,
    DateOnly Date,
    string? Location,
    Guid Version,
    int RoomCount,
    int ParticipantCount,
    int StaffCount,
    int PresentCount,
    int AbsentCount,
    int PendingCount,
    int AllocatedCount,
    int WithoutRoleCount)
{
    /// <summary>Carrega um evento com totais, ou <c>null</c> quando não existe.</summary>
    internal static Task<EventResponse?> FindAsync(AppDbContext dbContext, Guid eventId, CancellationToken cancellationToken) =>
        Project(dbContext.Events.AsNoTracking().Where(e => e.Id == eventId), dbContext.EventStaffMembers.AsNoTracking(), dbContext.EventRooms.AsNoTracking())
            .SingleOrDefaultAsync(cancellationToken);

    /// <summary>Projeção com totais, traduzível pelo EF (subconsultas por evento).</summary>
    internal static IQueryable<EventResponse> Project(IQueryable<Event> events, IQueryable<EventStaffMember> staff, IQueryable<EventRoom> rooms) =>
        events.Select(e => new EventResponse(
            e.Id,
            e.Name,
            e.Date,
            e.Location,
            e.Version,
            rooms.Any(r => r.EventId == e.Id)
                ? rooms.Count(r => r.EventId == e.Id)
                : staff.Where(s => s.EventId == e.Id && s.NormalizedRoom != null).Select(s => s.NormalizedRoom).Distinct().Count(),
            rooms.Where(r => r.EventId == e.Id).Sum(r => r.Participants ?? 0),
            staff.Count(s => s.EventId == e.Id),
            staff.Count(s => s.EventId == e.Id && s.Attendance == AttendanceStatus.Present),
            staff.Count(s => s.EventId == e.Id && s.Attendance == AttendanceStatus.Absent),
            staff.Count(s => s.EventId == e.Id && s.Attendance == AttendanceStatus.Pending),
            staff.Count(s => s.EventId == e.Id && s.IsAllocated),
            staff.Count(s => s.EventId == e.Id && s.RoleId == null)));
}
