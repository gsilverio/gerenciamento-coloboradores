using GestaoColaboradores.Api.Features.Roles.CreateRole;
using GestaoColaboradores.Api.Features.Roles.DeleteRole;
using GestaoColaboradores.Api.Features.Roles.ListRoles;
using GestaoColaboradores.Api.Features.Roles.UpdateRole;

namespace GestaoColaboradores.Api.Features.Roles;

/// <summary>Delegação das rotas do catálogo de funções (sem rotas próprias).</summary>
public static class RolesEndpointRegistration
{
    /// <summary>Registra os slices de funções.</summary>
    public static RouteGroupBuilder MapRolesEndpoints(this RouteGroupBuilder v1) =>
        v1.MapListRolesEndpoints()
            .MapCreateRoleEndpoints()
            .MapUpdateRoleEndpoints()
            .MapDeleteRoleEndpoints();
}
