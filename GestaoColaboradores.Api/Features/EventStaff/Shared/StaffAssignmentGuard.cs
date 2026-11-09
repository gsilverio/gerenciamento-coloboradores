using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.Shared;

/// <summary>Verificações compartilhadas por inclusão e alteração de colaboradores no evento.</summary>
internal static class StaffAssignmentGuard
{
    internal const string DuplicateCpf = "Este CPF já está alocado neste evento.";

    /// <summary>Monta os dados de domínio exigindo a função (ausente no JSON não vira valor padrão).</summary>
    internal static Result<StaffAssignmentData> ToData(string? fullName, string? cpf, Guid? roleId, string? room, string? notes) =>
        roleId is null || roleId == Guid.Empty
            ? Result<StaffAssignmentData>.Failure("Selecione a função.", 400)
            : Result<StaffAssignmentData>.Success(new StaffAssignmentData(fullName, cpf, roleId.Value, room, notes));

    /// <summary>Garante que a função existe no catálogo.</summary>
    internal static async Task<Result<Unit>> EnsureRoleExistsAsync(AppDbContext dbContext, Guid roleId, CancellationToken cancellationToken) =>
        await dbContext.StaffRoles.AnyAsync(r => r.Id == roleId, cancellationToken)
            ? Result<Unit>.Success(Unit.Value)
            : Result<Unit>.Failure("Função não encontrada. Cadastre-a em Funções.", 400);
}
