using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.RegisterStaffAllocation;

/// <summary>Alocação a registrar.</summary>
/// <param name="Allocated">true confirma a alocação; false desfaz.</param>
/// <param name="ExpectedVersion">Versão observada pelo cliente.</param>
public sealed record RegisterStaffAllocationRequest(bool? Allocated, Guid ExpectedVersion);

/// <summary>Confirma ou desfaz a alocação de um colaborador no evento.</summary>
public sealed class RegisterStaffAllocationCommandHandler(AppDbContext dbContext, TimeProvider clock, ILogger<RegisterStaffAllocationCommandHandler> logger)
{
    /// <summary>Atualiza a alocação respeitando a versão esperada.</summary>
    public async Task<Result<EventStaffMemberResponse>> HandleAsync(Guid eventId, Guid memberId, RegisterStaffAllocationRequest request, CancellationToken cancellationToken)
    {
        if (request.Allocated is null)
            return Result<EventStaffMemberResponse>.Failure("Informe se o colaborador está alocado.", 400);

        var member = await dbContext.EventStaffMembers.SingleOrDefaultAsync(s => s.EventId == eventId && s.Id == memberId, cancellationToken);
        if (member is null)
            return Result<EventStaffMemberResponse>.Failure(EventMessages.StaffMemberNotFound, 404);
        if (member.Version != request.ExpectedVersion)
            return Result<EventStaffMemberResponse>.Failure(EventMessages.StaleVersion, 409);

        member.RegisterAllocation(request.Allocated.Value, clock.GetUtcNow());
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<EventStaffMemberResponse>.Failure(EventMessages.StaleVersion, 409);
        }

        logger.LogInformation("Alocação {Allocated} registrada para o colaborador {StaffMemberId} no evento {EventId}", member.IsAllocated, memberId, eventId);
        var response = await EventStaffMemberResponse.FindAsync(dbContext, eventId, memberId, cancellationToken);
        return Result<EventStaffMemberResponse>.Success(response!);
    }
}
