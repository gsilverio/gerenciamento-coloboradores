using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.UpdateEventStaffMember;

/// <summary>Dados para alterar a alocação de um colaborador (a presença tem rota própria).</summary>
/// <param name="FullName">Nome completo.</param>
/// <param name="Cpf">CPF com ou sem máscara.</param>
/// <param name="RoleId">Função do catálogo.</param>
/// <param name="Room">Sala (opcional).</param>
/// <param name="Notes">Observação.</param>
/// <param name="ExpectedVersion">Versão observada pelo cliente.</param>
public sealed record UpdateEventStaffMemberRequest(string? FullName, string? Cpf, Guid? RoleId, string? Room, string? Notes, Guid ExpectedVersion);

/// <summary>Altera identificação, função, sala e observação de um colaborador do evento.</summary>
public sealed class UpdateEventStaffMemberCommandHandler(AppDbContext dbContext, TimeProvider clock, ILogger<UpdateEventStaffMemberCommandHandler> logger)
{
    /// <summary>Aplica a alteração respeitando versão, função existente e unicidade do CPF.</summary>
    public async Task<Result<EventStaffMemberResponse>> HandleAsync(Guid eventId, Guid memberId, UpdateEventStaffMemberRequest request, CancellationToken cancellationToken)
    {
        var member = await dbContext.EventStaffMembers.SingleOrDefaultAsync(s => s.EventId == eventId && s.Id == memberId, cancellationToken);
        if (member is null)
            return Result<EventStaffMemberResponse>.Failure(EventMessages.StaffMemberNotFound, 404);
        if (member.Version != request.ExpectedVersion)
            return Result<EventStaffMemberResponse>.Failure(EventMessages.StaleVersion, 409);

        var data = StaffAssignmentGuard.ToData(request.FullName, request.Cpf, request.RoleId, request.Room, request.Notes);
        if (!data.IsSuccess)
            return Result<EventStaffMemberResponse>.Failure(data.ErrorMessage!, data.ErrorStatusCode);

        var updated = member.Update(data.Value, clock.GetUtcNow());
        if (!updated.IsSuccess)
            return Result<EventStaffMemberResponse>.Failure(updated.ErrorMessage!, updated.ErrorStatusCode);

        var role = await StaffAssignmentGuard.EnsureRoleExistsAsync(dbContext, member.RoleId, cancellationToken);
        if (!role.IsSuccess)
            return Result<EventStaffMemberResponse>.Failure(role.ErrorMessage!, role.ErrorStatusCode);

        var cpf = member.Cpf;
        if (await dbContext.EventStaffMembers.AnyAsync(s => s.EventId == eventId && s.Id != memberId && s.Cpf == cpf, cancellationToken))
            return Result<EventStaffMemberResponse>.Failure(StaffAssignmentGuard.DuplicateCpf, 409);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<EventStaffMemberResponse>.Failure(EventMessages.StaleVersion, 409);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            return Result<EventStaffMemberResponse>.Failure(StaffAssignmentGuard.DuplicateCpf, 409);
        }

        logger.LogInformation("Colaborador {StaffMemberId} alterado no evento {EventId}", memberId, eventId);
        var response = await EventStaffMemberResponse.FindAsync(dbContext, eventId, memberId, cancellationToken);
        return Result<EventStaffMemberResponse>.Success(response!);
    }
}
