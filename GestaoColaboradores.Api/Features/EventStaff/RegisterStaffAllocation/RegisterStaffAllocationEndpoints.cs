using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventStaff.RegisterStaffAllocation;

/// <summary>Rota de registro de alocação.</summary>
public static class RegisterStaffAllocationEndpoints
{
    /// <summary>PUT /api/v1/events/{eventId}/staff/{staffMemberId}/allocation.</summary>
    public static RouteGroupBuilder MapRegisterStaffAllocationEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/events/{eventId:guid}/staff/{staffMemberId:guid}/allocation", async (Guid eventId, Guid staffMemberId,
                    RegisterStaffAllocationRequest request, RegisterStaffAllocationCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, staffMemberId, request, ct)).ToHttpResult())
            .WithName("RegisterStaffAllocation")
            .WithTags("Colaboradores do evento")
            .WithSummary("Registrar alocação")
            .WithDescription("Confirma (allocated=true) ou desfaz (false) a alocação. Exige expectedVersion; versão desatualizada retorna 409.")
            .Produces<EventStaffMemberResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
