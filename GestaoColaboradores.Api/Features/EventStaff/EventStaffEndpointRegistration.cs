using GestaoColaboradores.Api.Features.EventStaff.AddEventStaffMember;
using GestaoColaboradores.Api.Features.EventStaff.AddStaffFromCollaborators;
using GestaoColaboradores.Api.Features.EventStaff.ExportEventStaff;
using GestaoColaboradores.Api.Features.EventStaff.ImportEventStaff;
using GestaoColaboradores.Api.Features.EventStaff.ListEventStaff;
using GestaoColaboradores.Api.Features.EventStaff.ListEventStaffRooms;
using GestaoColaboradores.Api.Features.EventStaff.RegisterStaffAllocation;
using GestaoColaboradores.Api.Features.EventStaff.RegisterStaffAttendance;
using GestaoColaboradores.Api.Features.EventStaff.RemoveEventStaffMember;
using GestaoColaboradores.Api.Features.EventStaff.UpdateEventStaffMember;

namespace GestaoColaboradores.Api.Features.EventStaff;

/// <summary>Delegação das rotas de colaboradores do evento (sem rotas próprias).</summary>
public static class EventStaffEndpointRegistration
{
    /// <summary>Registra os slices de colaboradores do evento (rotas literais antes das parametrizadas).</summary>
    public static RouteGroupBuilder MapEventStaffEndpoints(this RouteGroupBuilder v1) =>
        v1.MapListEventStaffEndpoints()
            .MapListEventStaffRoomsEndpoints()
            .MapExportEventStaffEndpoints()
            .MapImportEventStaffEndpoints()
            .MapAddStaffFromCollaboratorsEndpoints()
            .MapAddEventStaffMemberEndpoints()
            .MapUpdateEventStaffMemberEndpoints()
            .MapRegisterStaffAttendanceEndpoints()
            .MapRegisterStaffAllocationEndpoints()
            .MapRemoveEventStaffMemberEndpoints();
}
