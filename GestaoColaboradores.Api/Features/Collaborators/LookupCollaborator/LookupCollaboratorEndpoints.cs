using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Collaborators.LookupCollaborator;

/// <summary>Rota de consulta global por CPF.</summary>
public static class LookupCollaboratorEndpoints
{
    /// <summary>GET /api/v1/collaborators/lookup.</summary>
    public static RouteGroupBuilder MapLookupCollaboratorEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/collaborators/lookup", async ([AsParameters] LookupCollaboratorQuery query, LookupCollaboratorQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(query, ct)).ToHttpResult())
            .WithName("LookupCollaborator")
            .WithTags("Base de colaboradores")
            .WithSummary("Consultar CPF em todo o sistema")
            .WithDescription("Para incluir no evento: indica se o CPF completo está na base da empresa, pendente nela, cadastrado só em outra empresa (apenas o nome) ou sem cadastro.")
            .Produces<CollaboratorLookupResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest);
        return v1;
    }
}
