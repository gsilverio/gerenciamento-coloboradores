using GestaoColaboradores.Api.Features.EventPositions.GetEventPositions;
using GestaoColaboradores.Api.Features.EventPositions.UpdateEventPositions;

namespace GestaoColaboradores.Api.Features.EventPositions;

/// <summary>Delegação das rotas de vagas sem sala (sem rotas próprias).</summary>
public static class EventPositionsEndpointRegistration
{
    /// <summary>Registra os slices de vagas sem sala.</summary>
    public static RouteGroupBuilder MapEventPositionsEndpoints(this RouteGroupBuilder v1) =>
        v1.MapGetEventPositionsEndpoints()
            .MapUpdateEventPositionsEndpoints();
}
