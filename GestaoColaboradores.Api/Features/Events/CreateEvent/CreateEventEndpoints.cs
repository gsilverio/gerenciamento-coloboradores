using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Events.CreateEvent;

/// <summary>Rota de cadastro de evento.</summary>
public static class CreateEventEndpoints
{
    /// <summary>POST /api/v1/events.</summary>
    public static RouteGroupBuilder MapCreateEventEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/events", async (CreateEventRequest request, CreateEventCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToCreatedHttpResult(e => $"/api/v1/events/{e.Id}"))
            .WithName("CreateEvent")
            .WithTags("Eventos")
            .WithSummary("Cadastrar evento")
            .WithDescription("Cadastra um evento (nome, data e local) e, opcionalmente, suas salas. Os colaboradores são alocados depois.")
            .Produces<EventResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest);
        return v1;
    }
}
