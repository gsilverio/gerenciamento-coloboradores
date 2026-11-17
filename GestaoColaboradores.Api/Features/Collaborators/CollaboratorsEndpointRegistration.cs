using GestaoColaboradores.Api.Features.Collaborators.GetSignUpTenant;
using GestaoColaboradores.Api.Features.Collaborators.ListCollaborators;
using GestaoColaboradores.Api.Features.Collaborators.ListSignUpRoles;
using GestaoColaboradores.Api.Features.Collaborators.SignUpCollaborator;

namespace GestaoColaboradores.Api.Features.Collaborators;

/// <summary>Delegação das rotas da base de colaboradores (sem rotas próprias).</summary>
public static class CollaboratorsEndpointRegistration
{
    /// <summary>Registra os slices da base de colaboradores e do "Trabalhe Conosco" público.</summary>
    public static RouteGroupBuilder MapCollaboratorsEndpoints(this RouteGroupBuilder v1) =>
        v1.MapGetSignUpTenantEndpoints()
            .MapListSignUpRolesEndpoints()
            .MapSignUpCollaboratorEndpoints()
            .MapListCollaboratorsEndpoints();
}
