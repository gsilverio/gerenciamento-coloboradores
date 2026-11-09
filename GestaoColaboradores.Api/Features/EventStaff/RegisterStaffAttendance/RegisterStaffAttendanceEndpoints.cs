using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventStaff.RegisterStaffAttendance;

/// <summary>Rota de registro de presença.</summary>
public static class RegisterStaffAttendanceEndpoints
{
    /// <summary>PUT /api/v1/events/{eventId}/staff/{staffMemberId}/attendance.</summary>
    public static RouteGroupBuilder MapRegisterStaffAttendanceEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/events/{eventId:guid}/staff/{staffMemberId:guid}/attendance", async (Guid eventId, Guid staffMemberId,
                    RegisterStaffAttendanceRequest request, RegisterStaffAttendanceCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, staffMemberId, request, ct)).ToHttpResult())
            .WithName("RegisterStaffAttendance")
            .WithTags("Colaboradores do evento")
            .WithSummary("Registrar presença")
            .WithDescription("Define a presença (Pending, Present, Absent). Exige expectedVersion; versão desatualizada retorna 409.")
            .Produces<EventStaffMemberResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
