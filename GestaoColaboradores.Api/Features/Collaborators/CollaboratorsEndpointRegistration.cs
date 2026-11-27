using GestaoColaboradores.Api.Features.Collaborators.DeletePendingCollaborator;
using GestaoColaboradores.Api.Features.Collaborators.GetPublicSignUpLink;
using GestaoColaboradores.Api.Features.Collaborators.GetSignUpLink;
using GestaoColaboradores.Api.Features.Collaborators.ImportCollaborators;
using GestaoColaboradores.Api.Features.Collaborators.IssueSignUpLink;
using GestaoColaboradores.Api.Features.Collaborators.LookupCollaborator;
using GestaoColaboradores.Api.Features.Collaborators.ListCollaborators;
using GestaoColaboradores.Api.Features.Collaborators.ListSignUpRoles;
using GestaoColaboradores.Api.Features.Collaborators.SetCollaboratorFavorite;
using GestaoColaboradores.Api.Features.Collaborators.SignUpCollaborator;

namespace GestaoColaboradores.Api.Features.Collaborators;

/// <summary>Delegação das rotas da base de colaboradores (sem rotas próprias).</summary>
public static class CollaboratorsEndpointRegistration
{
    /// <summary>Registra os slices da base de colaboradores e do "Trabalhe Conosco" público.</summary>
    public static RouteGroupBuilder MapCollaboratorsEndpoints(this RouteGroupBuilder v1) =>
        v1.MapGetPublicSignUpLinkEndpoints()
            .MapListSignUpRolesEndpoints()
            .MapSignUpCollaboratorEndpoints()
            .MapGetSignUpLinkEndpoints()
            .MapIssueSignUpLinkEndpoints()
            .MapListCollaboratorsEndpoints()
            .MapLookupCollaboratorEndpoints()
            .MapImportCollaboratorsEndpoints()
            .MapDeletePendingCollaboratorEndpoints()
            .MapSetCollaboratorFavoriteEndpoints();
}
