using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Security;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Collaborators.SignUpCollaborator;

/// <summary>Rota pública do "Trabalhe Conosco".</summary>
public static class SignUpCollaboratorEndpoints
{
    /// <summary>POST /api/v1/sign-up-links/{code}/collaborators.</summary>
    public static RouteGroupBuilder MapSignUpCollaboratorEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/sign-up-links/{code}/collaborators", async (string code, SignUpCollaboratorRequest request, SignUpCollaboratorCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(code, request, ct)).ToNoContentHttpResult())
            .AllowAnonymous()
            .UsePublicTenantBySignUpLink()
            .RequireRateLimiting(SecurityExtensions.AuthRateLimitPolicy)
            .WithName("SignUpCollaborator")
            .WithTags("Base de colaboradores")
            .WithSummary("Cadastrar-se na base de colaboradores (público)")
            .WithDescription("Autocadastro sem login (\"Trabalhe Conosco\") na empresa do link: nome, CPF, telefone/WhatsApp, endereço, função de " +
                             "interesse e observação, com aceite obrigatório do uso dos dados por essa empresa. Não devolve dados. CPF já cadastrado " +
                             "nesta empresa retorna 409; CPF cadastrado por outra só ganha o vínculo, com a mesma resposta de um cadastro novo. " +
                             "Link expirado retorna 409; código inexistente ou de empresa inativa, 404. Limitado por IP.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        return v1;
    }
}
