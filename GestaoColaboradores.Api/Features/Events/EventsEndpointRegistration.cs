using GestaoColaboradores.Api.Features.Events.CreateEvent;
using GestaoColaboradores.Api.Features.Events.DeleteEvent;
using GestaoColaboradores.Api.Features.Events.GetEvent;
using GestaoColaboradores.Api.Features.Events.ListEvents;
using GestaoColaboradores.Api.Features.Events.UpdateEvent;

namespace GestaoColaboradores.Api.Features.Events;

/// <summary>Delegação das rotas de eventos (sem rotas próprias).</summary>
public static class EventsEndpointRegistration
{
    /// <summary>Registra os slices de eventos.</summary>
    public static RouteGroupBuilder MapEventsEndpoints(this RouteGroupBuilder v1) =>
        v1.MapListEventsEndpoints()
            .MapCreateEventEndpoints()
            .MapGetEventEndpoints()
            .MapUpdateEventEndpoints()
            .MapDeleteEventEndpoints();
}
