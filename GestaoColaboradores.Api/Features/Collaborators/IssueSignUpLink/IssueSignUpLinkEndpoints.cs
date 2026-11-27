using GestaoColaboradores.Api.Features.Collaborators.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Collaborators.IssueSignUpLink;

/// <summary>Rota da base: gerar ou renovar o link do cadastro público.</summary>
public static class IssueSignUpLinkEndpoints
{
    /// <summary>POST /api/v1/collaborators/sign-up-link.</summary>
    public static RouteGroupBuilder MapIssueSignUpLinkEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/collaborators/sign-up-link", async (IssueSignUpLinkRequest request, IssueSignUpLinkCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(request, ct)).ToHttpResult())
            .WithName("IssueSignUpLink")
            .WithTags("Base de colaboradores")
            .WithSummary("Gerar ou renovar link do cadastro na base")
            .WithDescription("keepCode=false gera um link novo e invalida o anterior; keepCode=true renova o prazo do atual. Vale 7 dias. " +
                             "Exige a versão observada do link (expectedVersion; nula quando ainda não existe).")
            .Produces<SignUpLinkResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
