using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Collaborators.GetPublicSignUpLink;

/// <summary>Rota pública com a empresa e a situação do link de cadastro.</summary>
public static class GetPublicSignUpLinkEndpoints
{
    /// <summary>GET /api/v1/sign-up-links/{code}.</summary>
    public static RouteGroupBuilder MapGetPublicSignUpLinkEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/sign-up-links/{code}", async (string code, GetPublicSignUpLinkQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(code, ct)).ToHttpResult())
            .AllowAnonymous()
            .UsePublicTenantBySignUpLink()
            .WithName("GetPublicSignUpLink")
            .WithTags("Base de colaboradores")
            .WithSummary("Consultar link do cadastro público")
            .WithDescription("Sem login: nome da empresa do link do Trabalhe Conosco e a situação do link (Open ou Expired). " +
                             "Código inexistente ou de empresa inativa retorna 404.")
            .Produces<PublicSignUpLinkResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
