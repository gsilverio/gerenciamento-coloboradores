using GestaoColaboradores.Api.Features.Auth;
using GestaoColaboradores.Api.Features.Collaborators;
using GestaoColaboradores.Api.Features.EventPositions;
using GestaoColaboradores.Api.Features.EventRegistration;
using GestaoColaboradores.Api.Features.Events;
using GestaoColaboradores.Api.Features.EventRooms;
using GestaoColaboradores.Api.Features.EventStaff;
using GestaoColaboradores.Api.Features.Platform;
using GestaoColaboradores.Api.Features.Roles;
using GestaoColaboradores.Api.Features.TenantMembers;
using GestaoColaboradores.Api.Features.Users;
using GestaoColaboradores.Api.Infrastructure.Identity;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Infrastructure.Endpoints;

/// <summary>Índice único de rotas: delega aos <c>{Domain}EndpointRegistration</c> dos slices, sem rotas próprias.</summary>
internal static class EndpointRouteBuilderExtensions
{
    internal static IEndpointRouteBuilder MapAllEndpoints(this IEndpointRouteBuilder app)
    {
        // Toda rota exige autenticação (fallback policy), a troca da senha inicial e tenant ativo, salvo marcação explícita no slice.
        var v1 = app.MapGroup("/api/v1");
        v1.AddEndpointFilter<PasswordChangeRequiredFilter>();
        v1.AddEndpointFilter<TenantRequiredFilter>();
        v1.MapAuthEndpoints();
        v1.MapUsersEndpoints();
        v1.MapPlatformEndpoints();
        v1.MapTenantMembersEndpoints();
        v1.MapRolesEndpoints();
        v1.MapCollaboratorsEndpoints();
        v1.MapEventsEndpoints();
        v1.MapEventStaffEndpoints();
        v1.MapEventRoomsEndpoints();
        v1.MapEventPositionsEndpoints();
        v1.MapEventRegistrationEndpoints();
        return app;
    }
}
