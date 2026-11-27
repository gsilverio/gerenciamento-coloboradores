using GestaoColaboradores.Api.Features.EventRooms.CreateEventRoom;
using GestaoColaboradores.Api.Features.EventRooms.CreateEventRoomsFromStaff;
using GestaoColaboradores.Api.Features.EventRooms.DeleteEventRoom;
using GestaoColaboradores.Api.Features.EventRooms.ListEventRoomHistory;
using GestaoColaboradores.Api.Features.EventRooms.ListEventRooms;
using GestaoColaboradores.Api.Features.EventRooms.UpdateEventRoom;

namespace GestaoColaboradores.Api.Features.EventRooms;

/// <summary>Delegação das rotas de salas do evento (sem rotas próprias).</summary>
public static class EventRoomsEndpointRegistration
{
    /// <summary>Registra os slices de salas.</summary>
    public static RouteGroupBuilder MapEventRoomsEndpoints(this RouteGroupBuilder v1) =>
        v1.MapListEventRoomsEndpoints()
            .MapListEventRoomHistoryEndpoints()
            .MapCreateEventRoomEndpoints()
            .MapCreateEventRoomsFromStaffEndpoints()
            .MapUpdateEventRoomEndpoints()
            .MapDeleteEventRoomEndpoints();
}
