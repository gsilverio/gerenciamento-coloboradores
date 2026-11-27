using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventRooms.CreateEventRoomsFromStaff;

/// <summary>Rota de salas do evento: cadastrar salas digitadas.</summary>
public static class CreateEventRoomsFromStaffEndpoints
{
    /// <summary>POST /api/v1/events/{eventId}/rooms/from-staff.</summary>
    public static RouteGroupBuilder MapCreateEventRoomsFromStaffEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/events/{eventId:guid}/rooms/from-staff", async (Guid eventId, CreateEventRoomsFromStaffCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, ct)).ToHttpResult())
            .WithName("CreateEventRoomsFromStaff")
            .WithTags("Salas do evento")
            .WithSummary("Cadastrar salas digitadas")
            .WithDescription("Cadastra, com as vagas padrão, as salas já digitadas nas pessoas do evento que ainda não existem.")
            .Produces<CreateEventRoomsFromStaffResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
