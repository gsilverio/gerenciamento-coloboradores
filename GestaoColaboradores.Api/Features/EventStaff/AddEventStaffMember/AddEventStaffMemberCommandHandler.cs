using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.AddEventStaffMember;

/// <summary>Dados para alocar um colaborador no evento.</summary>
/// <param name="FullName">Nome completo.</param>
/// <param name="Cpf">CPF com ou sem máscara.</param>
/// <param name="RoleId">Função do catálogo.</param>
/// <param name="Room">Sala (opcional).</param>
/// <param name="Notes">Observação.</param>
public sealed record AddEventStaffMemberRequest(string? FullName, string? Cpf, Guid? RoleId, string? Room, string? Notes);

/// <summary>Aloca um colaborador no evento com presença pendente.</summary>
public sealed class AddEventStaffMemberCommandHandler(AppDbContext dbContext, ITenantContext tenantContext, TimeProvider clock, ILogger<AddEventStaffMemberCommandHandler> logger)
{
    /// <summary>Valida dados, função e unicidade do CPF no evento e persiste.</summary>
    public async Task<Result<EventStaffMemberResponse>> HandleAsync(Guid eventId, AddEventStaffMemberRequest request, CancellationToken cancellationToken)
    {
        if (!await dbContext.Events.AnyAsync(e => e.Id == eventId, cancellationToken))
            return Result<EventStaffMemberResponse>.Failure(EventMessages.EventNotFound, 404);

        var data = StaffAssignmentGuard.ToData(request.FullName, request.Cpf, request.RoleId, request.Room, request.Notes);
        if (!data.IsSuccess)
            return Result<EventStaffMemberResponse>.Failure(data.ErrorMessage!, data.ErrorStatusCode);

        var created = EventStaffMember.Create(tenantContext.RequireTenantId(), eventId, data.Value, clock.GetUtcNow());
        if (!created.IsSuccess)
            return Result<EventStaffMemberResponse>.Failure(created.ErrorMessage!, created.ErrorStatusCode);

        var member = created.Value;
        var role = await StaffAssignmentGuard.EnsureRoleExistsAsync(dbContext, member.RoleId, cancellationToken);
        if (!role.IsSuccess)
            return Result<EventStaffMemberResponse>.Failure(role.ErrorMessage!, role.ErrorStatusCode);

        var cpf = member.Cpf;
        if (await dbContext.EventStaffMembers.AnyAsync(s => s.EventId == eventId && s.Cpf == cpf, cancellationToken))
            return Result<EventStaffMemberResponse>.Failure(StaffAssignmentGuard.DuplicateCpf, 409);

        dbContext.EventStaffMembers.Add(member);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            return Result<EventStaffMemberResponse>.Failure(StaffAssignmentGuard.DuplicateCpf, 409);
        }

        logger.LogInformation("Colaborador {StaffMemberId} alocado no evento {EventId}", member.Id, eventId);
        var response = await EventStaffMemberResponse.FindAsync(dbContext, eventId, member.Id, cancellationToken);
        return Result<EventStaffMemberResponse>.Success(response!);
    }
}
