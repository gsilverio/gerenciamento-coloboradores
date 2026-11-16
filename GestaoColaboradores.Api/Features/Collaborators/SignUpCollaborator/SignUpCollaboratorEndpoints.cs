using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Security;

namespace GestaoColaboradores.Api.Features.Collaborators.SignUpCollaborator;

/// <summary>Rota pública do "Trabalhe Conosco".</summary>
public static class SignUpCollaboratorEndpoints
{
    /// <summary>POST /api/v1/collaborators/sign-up.</summary>
    public static RouteGroupBuilder MapSignUpCollaboratorEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/collaborators/sign-up", async (SignUpCollaboratorRequest request, SignUpCollaboratorCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToNoContentHttpResult())
            .AllowAnonymous()
            .RequireRateLimiting(SecurityExtensions.AuthRateLimitPolicy)
            .WithName("SignUpCollaborator")
            .WithTags("Base de colaboradores")
            .WithSummary("Cadastrar-se na base de colaboradores (público)")
            .WithDescription("Autocadastro sem login (\"Trabalhe Conosco\"): nome, CPF, telefone/WhatsApp, endereço, função de interesse e observação, " +
                             "com aceite obrigatório do uso dos dados. Não devolve dados. CPF já cadastrado retorna 409. Limitado por IP.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status429TooManyRequests);
        return v1;
    }
}
