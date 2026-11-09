using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.Roles;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Roles.Shared;

/// <summary>Função do catálogo com a quantidade de alocações que a utilizam.</summary>
/// <param name="Id">Identificador.</param>
/// <param name="Name">Nome.</param>
/// <param name="Description">Descrição.</param>
/// <param name="Version">Versão atual, enviada de volta em edições.</param>
/// <param name="StaffCount">Alocações (em todos os eventos) que usam a função.</param>
public sealed record StaffRoleResponse(Guid Id, string Name, string? Description, Guid Version, int StaffCount)
{
    /// <summary>Projeção com contagem de uso, traduzível pelo EF.</summary>
    internal static IQueryable<StaffRoleResponse> Project(IQueryable<StaffRole> roles, IQueryable<EventStaffMember> staff) =>
        roles.Select(r => new StaffRoleResponse(r.Id, r.Name, r.Description, r.Version, staff.Count(s => s.RoleId == r.Id)));

    /// <summary>Carrega uma função, ou <c>null</c>.</summary>
    internal static Task<StaffRoleResponse?> FindAsync(AppDbContext dbContext, Guid roleId, CancellationToken cancellationToken) =>
        Project(dbContext.StaffRoles.AsNoTracking().Where(r => r.Id == roleId), dbContext.EventStaffMembers.AsNoTracking())
            .SingleOrDefaultAsync(cancellationToken);
}

/// <summary>Mensagens do catálogo de funções.</summary>
internal static class StaffRoleMessages
{
    internal const string NotFound = "Função não encontrada.";
    internal const string DuplicateName = "Já existe uma função com este nome.";
    internal const string StaleVersion = "A função foi alterada por outra pessoa. Recarregue os dados e revise a alteração.";
}
