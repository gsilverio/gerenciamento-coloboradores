using GestaoColaboradores.Api.Common.Pagination;
using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Collaborators.ListCollaborators;

/// <summary>Rota de listagem da base de colaboradores.</summary>
public static class ListCollaboratorsEndpoints
{
    /// <summary>GET /api/v1/collaborators.</summary>
    public static RouteGroupBuilder MapListCollaboratorsEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/collaborators", async ([AsParameters] ListCollaboratorsQuery query, [AsParameters] PaginationRequest pagination,
                    ListCollaboratorsQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(query, pagination, ct)).ToHttpResult())
            .WithName("ListCollaborators")
            .WithTags("Base de colaboradores")
            .WithSummary("Listar base de colaboradores")
            .WithDescription("Lista paginada em ordem alfabética, com busca por nome ou CPF e filtros por função de interesse, cidade, UF, favoritos e cadastros pendentes. " +
                             "notInEventId remove quem já está alocado no evento (mesmo CPF).")
            .Produces<Page<CollaboratorResponse>>();
        return v1;
    }
}
