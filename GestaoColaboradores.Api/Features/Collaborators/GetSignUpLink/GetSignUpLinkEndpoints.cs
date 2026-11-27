using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Collaborators.GetSignUpLink;

/// <summary>Rota da base: consultar o link do cadastro público.</summary>
public static class GetSignUpLinkEndpoints
{
    /// <summary>GET /api/v1/collaborators/sign-up-link.</summary>
    public static RouteGroupBuilder MapGetSignUpLinkEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/collaborators/sign-up-link", async (GetSignUpLinkQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(ct)).ToHttpResult())
            .WithName("GetSignUpLink")
            .WithTags("Base de colaboradores")
            .WithSummary("Consultar link do cadastro na base")
            .WithDescription("Código e validade do link do cadastro público (\"Trabalhe Conosco\") da empresa ativa; code nulo se ainda não foi gerado.")
            .Produces<SignUpLinkResponse>();
        return v1;
    }
}
