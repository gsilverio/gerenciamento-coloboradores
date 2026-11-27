using System.Security.Claims;
using GestaoColaboradores.Api.Domain.Tutorials;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Tenancy;

namespace GestaoColaboradores.Api.Features.Auth.CompleteTutorial;

/// <summary>Rota de conclusão de tutorial.</summary>
public static class CompleteTutorialEndpoints
{
    /// <summary>PUT /api/v1/auth/me/tutorials/{tutorial}.</summary>
    public static RouteGroupBuilder MapCompleteTutorialEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPut("/auth/me/tutorials/{tutorial}", async (Tutorial tutorial, ClaimsPrincipal user, CompleteTutorialCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(tutorial, user, ct)).ToNoContentHttpResult())
            .AllowWithoutTenant()
            .WithName("CompleteTutorial")
            .WithTags("Autenticação")
            .WithSummary("Registrar tutorial visto")
            .WithDescription("Registra que o usuário autenticado concluiu ou dispensou o tutorial, que deixa de abrir sozinho em " +
                             "qualquer empresa ou navegador. Repetir a chamada não tem efeito.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        return v1;
    }
}
