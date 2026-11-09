using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventStaff.ListEventStaff;

/// <summary>Rota de listagem de colaboradores do evento.</summary>
public static class ListEventStaffEndpoints
{
    /// <summary>GET /api/v1/events/{eventId}/staff.</summary>
    public static RouteGroupBuilder MapListEventStaffEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/events/{eventId:guid}/staff", async (Guid eventId, [AsParameters] ListEventStaffQuery query,
                    [AsParameters] PaginationRequest pagination, ListEventStaffQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, query, pagination, ct)).ToHttpResult())
            .WithName("ListEventStaff")
            .WithTags("Colaboradores do evento")
            .WithSummary("Listar colaboradores do evento")
            .WithDescription("Lista paginada com filtros por nome/CPF, função, sala (ou sem sala) e presença. Ordenação: sala, função e nome; sem sala por último.")
            .Produces<Page<EventStaffMemberResponse>>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
