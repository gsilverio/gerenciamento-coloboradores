using GestaoColaboradores.Api.Features.TenantMembers.AddTenantMember;
using GestaoColaboradores.Api.Features.TenantMembers.ListTenantMembers;
using GestaoColaboradores.Api.Features.TenantMembers.ResetTenantMemberPassword;
using GestaoColaboradores.Api.Features.TenantMembers.UpdateTenantMember;

namespace GestaoColaboradores.Api.Features.TenantMembers;

/// <summary>Registro das rotas de usuários da empresa ativa.</summary>
public static class TenantMembersEndpointRegistration
{
    /// <summary>Registra os slices de usuários da empresa.</summary>
    public static RouteGroupBuilder MapTenantMembersEndpoints(this RouteGroupBuilder v1) =>
        v1.MapListTenantMembersEndpoints()
            .MapAddTenantMemberEndpoints()
            .MapUpdateTenantMemberEndpoints()
            .MapResetTenantMemberPasswordEndpoints();
}
