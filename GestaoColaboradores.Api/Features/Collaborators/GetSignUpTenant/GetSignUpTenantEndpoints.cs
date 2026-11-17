using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Collaborators.GetSignUpTenant;

/// <summary>Rota pública com a empresa do "Trabalhe Conosco".</summary>
public static class GetSignUpTenantEndpoints
{
    /// <summary>GET /api/v1/public/{slug}.</summary>
    public static RouteGroupBuilder MapGetSignUpTenantEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/public/{slug}", async (string slug, GetSignUpTenantQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(ct)).ToHttpResult())
            .AllowAnonymous()
            .UsePublicTenantBySlug()
            .WithName("GetSignUpTenant")
            .WithTags("Base de colaboradores")
            .WithSummary("Consultar empresa do cadastro público")
            .WithDescription("Sem login: nome e slug da empresa do link do Trabalhe Conosco, para o título e o texto do aceite. " +
                             "Slug inexistente ou de empresa inativa retorna 404.")
            .Produces<SignUpTenantResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
