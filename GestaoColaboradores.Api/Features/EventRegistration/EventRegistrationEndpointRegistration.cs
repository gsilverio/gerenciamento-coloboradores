using GestaoColaboradores.Api.Features.EventRegistration.GetEventRegistration;
using GestaoColaboradores.Api.Features.EventRegistration.GetPublicEvent;
using GestaoColaboradores.Api.Features.EventRegistration.IssueRegistrationLink;
using GestaoColaboradores.Api.Features.EventRegistration.ListEventLinkRoles;
using GestaoColaboradores.Api.Features.EventRegistration.RegisterByCpf;
using GestaoColaboradores.Api.Features.EventRegistration.RegisterWithSignUp;
using GestaoColaboradores.Api.Features.EventRegistration.UpdateEventRegistration;

namespace GestaoColaboradores.Api.Features.EventRegistration;

/// <summary>Delegação das rotas de inscrição em evento (sem rotas próprias).</summary>
public static class EventRegistrationEndpointRegistration
{
    /// <summary>Registra os slices de inscrição em evento.</summary>
    public static RouteGroupBuilder MapEventRegistrationEndpoints(this RouteGroupBuilder v1) =>
        v1.MapGetPublicEventEndpoints()
            .MapListEventLinkRolesEndpoints()
            .MapRegisterByCpfEndpoints()
            .MapRegisterWithSignUpEndpoints()
            .MapGetEventRegistrationEndpoints()
            .MapUpdateEventRegistrationEndpoints()
            .MapIssueRegistrationLinkEndpoints();
}
