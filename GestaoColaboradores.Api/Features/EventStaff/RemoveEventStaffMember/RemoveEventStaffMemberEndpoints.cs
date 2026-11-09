using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventStaff.RemoveEventStaffMember;

/// <summary>Rota de remoção de colaborador do evento.</summary>
public static class RemoveEventStaffMemberEndpoints
{
    /// <summary>DELETE /api/v1/events/{eventId}/staff/{staffMemberId}.</summary>
    public static RouteGroupBuilder MapRemoveEventStaffMemberEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapDelete("/events/{eventId:guid}/staff/{staffMemberId:guid}", async (Guid eventId, Guid staffMemberId,
                    RemoveEventStaffMemberCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, staffMemberId, ct)).ToNoContentHttpResult())
            .WithName("RemoveEventStaffMember")
            .WithTags("Colaboradores do evento")
            .WithSummary("Remover colaborador do evento")
            .WithDescription("Remove a alocação do colaborador neste evento.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
