using GestaoColaboradores.Api.Features.Platform.AddPlatformTenantMember;
using GestaoColaboradores.Api.Features.Platform.CreateTenant;
using GestaoColaboradores.Api.Features.Platform.ListPlatformUsers;
using GestaoColaboradores.Api.Features.Platform.ListTenants;
using GestaoColaboradores.Api.Features.Platform.ResetPlatformUserPassword;
using GestaoColaboradores.Api.Features.Platform.UpdatePlatformTenantMember;
using GestaoColaboradores.Api.Features.Platform.UpdatePlatformUser;
using GestaoColaboradores.Api.Features.Platform.UpdateTenant;

namespace GestaoColaboradores.Api.Features.Platform;

/// <summary>Registro das rotas exclusivas do administrador da plataforma.</summary>
public static class PlatformEndpointRegistration
{
    /// <summary>Registra os slices de plataforma.</summary>
    public static RouteGroupBuilder MapPlatformEndpoints(this RouteGroupBuilder v1) =>
        v1.MapListTenantsEndpoints()
            .MapCreateTenantEndpoints()
            .MapUpdateTenantEndpoints()
            .MapAddPlatformTenantMemberEndpoints()
            .MapUpdatePlatformTenantMemberEndpoints()
            .MapListPlatformUsersEndpoints()
            .MapUpdatePlatformUserEndpoints()
            .MapResetPlatformUserPasswordEndpoints();
}
