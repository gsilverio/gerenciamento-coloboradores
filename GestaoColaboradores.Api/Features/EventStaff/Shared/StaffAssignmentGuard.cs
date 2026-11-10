using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.Shared;

/// <summary>Verificações compartilhadas por inclusão e alteração de colaboradores no evento.</summary>
internal static class StaffAssignmentGuard
{
    internal const string DuplicateCpf = "Este CPF já está alocado neste evento.";

    /// <summary>Monta os dados de domínio. A função é opcional (pré-cadastro importado sem função).</summary>
    internal static Result<StaffAssignmentData> ToData(string? fullName, string? cpf, Guid? roleId, string? room, string? notes) =>
        Result<StaffAssignmentData>.Success(new StaffAssignmentData(fullName, cpf, roleId, room, notes));

    /// <summary>Garante que a função informada existe no catálogo (sem função é aceito).</summary>
    internal static async Task<Result<Unit>> EnsureRoleExistsAsync(AppDbContext dbContext, Guid? roleId, CancellationToken cancellationToken) =>
        roleId is null || await dbContext.StaffRoles.AnyAsync(r => r.Id == roleId, cancellationToken)
            ? Result<Unit>.Success(Unit.Value)
            : Result<Unit>.Failure("Função não encontrada. Cadastre-a em Funções.", 400);
}
