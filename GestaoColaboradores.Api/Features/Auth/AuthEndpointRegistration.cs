using GestaoColaboradores.Api.Features.Auth.ChangePassword;
using GestaoColaboradores.Api.Features.Auth.CompleteTutorial;
using GestaoColaboradores.Api.Features.Auth.GetCurrentUser;
using GestaoColaboradores.Api.Features.Auth.Login;
using GestaoColaboradores.Api.Features.Auth.Logout;
using GestaoColaboradores.Api.Features.Auth.RefreshSession;
using GestaoColaboradores.Api.Features.Auth.SwitchTenant;

namespace GestaoColaboradores.Api.Features.Auth;

/// <summary>Delegação das rotas de autenticação (sem rotas próprias).</summary>
public static class AuthEndpointRegistration
{
    /// <summary>Registra os slices de autenticação.</summary>
    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder v1) =>
        v1.MapLoginEndpoints()
            .MapRefreshSessionEndpoints()
            .MapLogoutEndpoints()
            .MapGetCurrentUserEndpoints()
            .MapCompleteTutorialEndpoints()
            .MapChangePasswordEndpoints()
            .MapSwitchTenantEndpoints();
}
