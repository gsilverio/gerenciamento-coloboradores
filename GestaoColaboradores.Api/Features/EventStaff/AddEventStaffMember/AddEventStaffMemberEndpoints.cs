using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventStaff.AddEventStaffMember;

/// <summary>Rota de alocação de colaborador.</summary>
public static class AddEventStaffMemberEndpoints
{
    /// <summary>POST /api/v1/events/{eventId}/staff.</summary>
    public static RouteGroupBuilder MapAddEventStaffMemberEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/events/{eventId:guid}/staff", async (Guid eventId, AddEventStaffMemberRequest request,
                    AddEventStaffMemberCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, request, ct)).ToCreatedHttpResult(m => $"/api/v1/events/{eventId}/staff/{m.Id}"))
            .WithName("AddEventStaffMember")
            .WithTags("Colaboradores do evento")
            .WithSummary("Alocar colaborador no evento")
            .WithDescription("Inclui a pessoa do CPF com função (catálogo), sala (texto livre) e observação. Quem está na base usa o nome do cadastro; quem não está entra também na base, como cadastro pendente, com o nome enviado. Presença inicia como Pending. CPF repetido no evento retorna 409.")
            .Produces<EventStaffMemberResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
