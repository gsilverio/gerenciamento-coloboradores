using GestaoColaboradores.Api.Features.Events;
using GestaoColaboradores.Api.Features.EventStaff;
using GestaoColaboradores.Api.Features.Roles;

namespace GestaoColaboradores.Api.Infrastructure.Endpoints;

/// <summary>Índice único de rotas: delega aos <c>{Domain}EndpointRegistration</c> dos slices, sem rotas próprias.</summary>
internal static class EndpointRouteBuilderExtensions
{
    internal static IEndpointRouteBuilder MapAllEndpoints(this IEndpointRouteBuilder app)
    {
        var v1 = app.MapGroup("/api/v1");
        v1.MapRolesEndpoints();
        v1.MapEventsEndpoints();
        v1.MapEventStaffEndpoints();
        return app;
    }
}
