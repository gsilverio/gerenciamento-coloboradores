using System.Text.Json.Serialization;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.RegisterStaffAttendance;

/// <summary>Presença a registrar.</summary>
/// <param name="Attendance">Pending, Present ou Absent.</param>
/// <param name="ExpectedVersion">Versão observada pelo cliente.</param>
public sealed record RegisterStaffAttendanceRequest(
    [property: JsonConverter(typeof(StrictStringEnumConverter<AttendanceStatus>))] AttendanceStatus? Attendance,
    Guid ExpectedVersion);

/// <summary>Registra a presença de um colaborador no evento.</summary>
public sealed class RegisterStaffAttendanceCommandHandler(AppDbContext dbContext, TimeProvider clock, ILogger<RegisterStaffAttendanceCommandHandler> logger)
{
    /// <summary>Atualiza a presença respeitando a versão esperada.</summary>
    public async Task<Result<EventStaffMemberResponse>> HandleAsync(Guid eventId, Guid memberId, RegisterStaffAttendanceRequest request, CancellationToken cancellationToken)
    {
        if (request.Attendance is null)
            return Result<EventStaffMemberResponse>.Failure("Informe a presença.", 400);

        var member = await dbContext.EventStaffMembers.SingleOrDefaultAsync(s => s.EventId == eventId && s.Id == memberId, cancellationToken);
        if (member is null)
            return Result<EventStaffMemberResponse>.Failure(EventMessages.StaffMemberNotFound, 404);
        if (member.Version != request.ExpectedVersion)
            return Result<EventStaffMemberResponse>.Failure(EventMessages.StaleVersion, 409);

        var registered = member.RegisterAttendance(request.Attendance.Value, clock.GetUtcNow());
        if (!registered.IsSuccess)
            return Result<EventStaffMemberResponse>.Failure(registered.ErrorMessage!, registered.ErrorStatusCode);

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<EventStaffMemberResponse>.Failure(EventMessages.StaleVersion, 409);
        }

        logger.LogInformation("Presença {Attendance} registrada para o colaborador {StaffMemberId} no evento {EventId}", member.Attendance, memberId, eventId);
        var response = await EventStaffMemberResponse.FindAsync(dbContext, eventId, memberId, cancellationToken);
        return Result<EventStaffMemberResponse>.Success(response!);
    }
}
