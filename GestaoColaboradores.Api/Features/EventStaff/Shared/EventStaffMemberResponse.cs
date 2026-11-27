using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.Roles;
using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.Shared;

/// <summary>Colaborador alocado no evento.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="FullName">Nome completo.</param>
/// <param name="Cpf">CPF (11 dígitos, sem máscara).</param>
/// <param name="RoleId">Função do catálogo, quando atribuída.</param>
/// <param name="RoleName">Nome atual da função, quando atribuída.</param>
/// <param name="Room">Sala, quando houver.</param>
/// <param name="Attendance">Presença (<see cref="AttendanceStatus"/>: Pending, Present, Absent).</param>
/// <param name="Allocated">Alocação confirmada.</param>
/// <param name="Notes">Observação.</param>
/// <param name="Version">Versão atual, enviada de volta em edições.</param>
/// <param name="CollaboratorId">Cadastro da base de origem, quando vinculado pela base.</param>
/// <param name="RoomUnregistered">A sala digitada não está entre as salas cadastradas do evento (falso se o evento não tem salas cadastradas).</param>
/// <param name="PreferredRoles">Funções de interesse do cadastro da base, em ordem; independentes da função no evento.</param>
/// <param name="IsFavorite">Favorito da empresa.</param>
public sealed record EventStaffMemberResponse(
    Guid Id,
    string FullName,
    string Cpf,
    Guid? RoleId,
    string? RoleName,
    string? Room,
    string Attendance,
    bool Allocated,
    string? Notes,
    Guid Version,
    Guid? CollaboratorId,
    bool RoomUnregistered,
    IReadOnlyList<RoleOptionResponse> PreferredRoles,
    bool IsFavorite)
{
    /// <summary>Linha intermediária da consulta (membro + função), permitindo filtrar e ordenar antes de projetar.</summary>
    /// <remarks>Inicialização por membros (não construtor posicional) para que o EF traduza o acesso às propriedades.</remarks>
    internal sealed class Row
    {
        /// <summary>Colaborador.</summary>
        public required EventStaffMember Member { get; init; }

        /// <summary>Função, quando atribuída.</summary>
        public StaffRole? Role { get; init; }

        /// <summary>Sala digitada fora das cadastradas.</summary>
        public bool RoomUnregistered { get; init; }

        /// <summary>Vínculo da pessoa com a base da empresa, quando houver.</summary>
        public TenantCollaborator? Link { get; init; }

        /// <summary>Nome da 1ª opção de função.</summary>
        public string? FirstRole { get; init; }

        /// <summary>Nome da 2ª opção de função.</summary>
        public string? SecondRole { get; init; }

        /// <summary>Nome da 3ª opção de função.</summary>
        public string? ThirdRole { get; init; }
    }

    /// <summary>Junta membros e funções (left join: pré-cadastros sem função) mantendo tipos de domínio para filtros e ordenação.</summary>
    internal static IQueryable<Row> Join(IQueryable<EventStaffMember> staff, IQueryable<StaffRole> roles, IQueryable<EventRoom> rooms, IQueryable<TenantCollaborator> links) =>
        from member in staff
        join role in roles on member.RoleId equals role.Id into memberRoles
        from role in memberRoles.DefaultIfEmpty()
        join link in links on member.CollaboratorId equals link.CollaboratorId into memberLinks
        from link in memberLinks.DefaultIfEmpty()
        select new Row
        {
            Member = member,
            Role = role,
            RoomUnregistered = member.NormalizedRoom != null
                && rooms.Any(r => r.EventId == member.EventId)
                && !rooms.Any(r => r.EventId == member.EventId && r.NormalizedNumber == member.NormalizedRoom),
            Link = link,
            FirstRole = roles.Where(r => r.Id == link.PreferredRoleId).Select(r => r.Name).FirstOrDefault(),
            SecondRole = roles.Where(r => r.Id == link.SecondRoleId).Select(r => r.Name).FirstOrDefault(),
            ThirdRole = roles.Where(r => r.Id == link.ThirdRoleId).Select(r => r.Name).FirstOrDefault(),
        };

    /// <summary>
    /// Ordem padrão (lista e exportação): sala por tamanho e texto ("101" &lt; "210" &lt; "1010"), função e nome;
    /// sem sala e sem função por último; desempate por Id.
    /// </summary>
    internal static IOrderedQueryable<Row> OrderForListing(IQueryable<Row> rows) =>
        rows.OrderBy(row => row.Member.NormalizedRoom == null)
            .ThenBy(row => row.Member.NormalizedRoom == null ? 0 : row.Member.NormalizedRoom.Length)
            .ThenBy(row => row.Member.NormalizedRoom)
            .ThenBy(row => row.Role == null)
            .ThenBy(row => row.Role == null ? null : row.Role.NormalizedName)
            .ThenBy(row => row.Member.NormalizedName)
            .ThenBy(row => row.Member.Id);

    /// <summary>Projeção para o contrato HTTP.</summary>
    internal static IQueryable<EventStaffMemberResponse> Project(IQueryable<Row> rows) =>
        rows.Select(row => new EventStaffMemberResponse(
            row.Member.Id,
            row.Member.FullName,
            row.Member.Cpf.Value,
            row.Member.RoleId,
            row.Role == null ? null : row.Role.Name,
            row.Member.Room,
            AttendanceName(row.Member.Attendance),
            row.Member.IsAllocated,
            row.Member.Notes,
            row.Member.Version,
            row.Member.CollaboratorId,
            row.RoomUnregistered,
            RoleOptionResponse.Ranked(
                row.Link == null ? null : row.Link.PreferredRoleId, row.FirstRole,
                row.Link == null ? null : row.Link.SecondRoleId, row.SecondRole,
                row.Link == null ? null : row.Link.ThirdRoleId, row.ThirdRole),
            row.Link != null && row.Link.IsFavorite));

    /// <summary>
    /// Nome do membro C# (contrato HTTP). Avaliado no cliente de propósito: <c>ToString()</c> dentro da consulta
    /// seria traduzido pelo PostgreSQL para o rótulo do ENUM nativo (<c>pending</c>), não para <c>Pending</c>.
    /// </summary>
    private static string AttendanceName(AttendanceStatus status) => status.ToString();

    /// <summary>Carrega um colaborador do evento, ou <c>null</c>.</summary>
    internal static Task<EventStaffMemberResponse?> FindAsync(AppDbContext dbContext, Guid eventId, Guid memberId, CancellationToken cancellationToken) =>
        Project(Join(
                dbContext.EventStaffMembers.AsNoTracking().Where(s => s.EventId == eventId && s.Id == memberId),
                dbContext.StaffRoles.AsNoTracking(),
                dbContext.EventRooms.AsNoTracking(),
                dbContext.TenantCollaborators.AsNoTracking()))
            .SingleOrDefaultAsync(cancellationToken);
}
