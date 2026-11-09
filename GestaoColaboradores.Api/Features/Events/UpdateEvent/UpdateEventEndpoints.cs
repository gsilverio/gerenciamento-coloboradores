using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Events.UpdateEvent;

/// <summary>Rota de alteração de evento.</summary>
public static class UpdateEventEndpoints
{
    /// <summary>PUT /api/v1/events/{eventId}.</summary>
    public static RouteGroupBuilder MapUpdateEventEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/events/{eventId:guid}", async (Guid eventId, UpdateEventRequest request, UpdateEventCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, request, ct)).ToHttpResult())
            .WithName("UpdateEvent")
            .WithTags("Eventos")
            .WithSummary("Alterar evento")
            .WithDescription("Altera nome, data e local. Exige a versão observada (expectedVersion); versão desatualizada retorna 409.")
            .Produces<EventResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
