using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventStaff.UpdateEventStaffMember;

/// <summary>Rota de alteração de colaborador do evento.</summary>
public static class UpdateEventStaffMemberEndpoints
{
    /// <summary>PUT /api/v1/events/{eventId}/staff/{staffMemberId}.</summary>
    public static RouteGroupBuilder MapUpdateEventStaffMemberEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/events/{eventId:guid}/staff/{staffMemberId:guid}", async (Guid eventId, Guid staffMemberId,
                    UpdateEventStaffMemberRequest request, UpdateEventStaffMemberCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, staffMemberId, request, ct)).ToHttpResult())
            .WithName("UpdateEventStaffMember")
            .WithTags("Colaboradores do evento")
            .WithSummary("Alterar colaborador do evento")
            .WithDescription("Altera nome, CPF, função, sala e observação. Exige expectedVersion; versão desatualizada ou CPF repetido retornam 409.")
            .Produces<EventStaffMemberResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
