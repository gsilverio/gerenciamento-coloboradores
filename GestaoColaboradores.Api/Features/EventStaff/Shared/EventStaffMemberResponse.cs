using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.Roles;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.Shared;

/// <summary>Colaborador alocado no evento.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="FullName">Nome completo.</param>
/// <param name="Cpf">CPF (11 dígitos, sem máscara).</param>
/// <param name="RoleId">Função do catálogo.</param>
/// <param name="RoleName">Nome atual da função.</param>
/// <param name="Room">Sala, quando houver.</param>
/// <param name="Attendance">Presença (<see cref="AttendanceStatus"/>: Pending, Present, Absent).</param>
/// <param name="Notes">Observação.</param>
/// <param name="Version">Versão atual, enviada de volta em edições.</param>
public sealed record EventStaffMemberResponse(
    Guid Id,
    string FullName,
    string Cpf,
    Guid RoleId,
    string RoleName,
    string? Room,
    string Attendance,
    string? Notes,
    Guid Version)
{
    /// <summary>Linha intermediária da consulta (membro + função), permitindo filtrar e ordenar antes de projetar.</summary>
    /// <remarks>Inicialização por membros (não construtor posicional) para que o EF traduza o acesso às propriedades.</remarks>
    internal sealed class Row
    {
        /// <summary>Colaborador.</summary>
        public required EventStaffMember Member { get; init; }

        /// <summary>Função.</summary>
        public required StaffRole Role { get; init; }
    }

    /// <summary>Junta membros e funções mantendo tipos de domínio para filtros e ordenação.</summary>
    internal static IQueryable<Row> Join(IQueryable<EventStaffMember> staff, IQueryable<StaffRole> roles) =>
        from member in staff
        join role in roles on member.RoleId equals role.Id
        select new Row { Member = member, Role = role };

    /// <summary>Projeção para o contrato HTTP.</summary>
    internal static IQueryable<EventStaffMemberResponse> Project(IQueryable<Row> rows) =>
        rows.Select(row => new EventStaffMemberResponse(
            row.Member.Id,
            row.Member.FullName,
            row.Member.Cpf.Value,
            row.Member.RoleId,
            row.Role.Name,
            row.Member.Room,
            row.Member.Attendance.ToString(),
            row.Member.Notes,
            row.Member.Version));

    /// <summary>Carrega um colaborador do evento, ou <c>null</c>.</summary>
    internal static Task<EventStaffMemberResponse?> FindAsync(AppDbContext dbContext, Guid eventId, Guid memberId, CancellationToken cancellationToken) =>
        Project(Join(
                dbContext.EventStaffMembers.AsNoTracking().Where(s => s.EventId == eventId && s.Id == memberId),
                dbContext.StaffRoles.AsNoTracking()))
            .SingleOrDefaultAsync(cancellationToken);
}
