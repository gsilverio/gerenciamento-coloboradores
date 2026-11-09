using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.RemoveEventStaffMember;

/// <summary>Remove a alocação de um colaborador do evento.</summary>
public sealed class RemoveEventStaffMemberCommandHandler(AppDbContext dbContext, ILogger<RemoveEventStaffMemberCommandHandler> logger)
{
    /// <summary>Exclui a alocação.</summary>
    public async Task<Result<Unit>> HandleAsync(Guid eventId, Guid memberId, CancellationToken cancellationToken)
    {
        var member = await dbContext.EventStaffMembers.SingleOrDefaultAsync(s => s.EventId == eventId && s.Id == memberId, cancellationToken);
        if (member is null)
            return Result<Unit>.Failure(EventMessages.StaffMemberNotFound, 404);

        dbContext.EventStaffMembers.Remove(member);
        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Colaborador {StaffMemberId} removido do evento {EventId}", memberId, eventId);
        return Result<Unit>.Success(Unit.Value);
    }
}
