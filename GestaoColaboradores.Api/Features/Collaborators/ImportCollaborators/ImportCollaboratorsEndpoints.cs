using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.Collaborators.ImportCollaborators;

/// <summary>Rota de importação da base.</summary>
public static class ImportCollaboratorsEndpoints
{
    /// <summary>POST /api/v1/collaborators/import (multipart/form-data, campo <c>file</c>).</summary>
    public static RouteGroupBuilder MapImportCollaboratorsEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/collaborators/import", async (IFormFile? file, ImportCollaboratorsCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(file, ct)).ToHttpResult())
            // Autenticação por bearer token, sem cookie de sessão nesta rota: não há o que proteger com antiforgery.
            .DisableAntiforgery()
            .Accepts<IFormFile>("multipart/form-data")
            .WithName("ImportCollaborators")
            .WithTags("Base de colaboradores")
            .WithSummary("Importar planilha para a base")
            .WithDescription("Inclui cadastros pendentes a partir de .xlsx ou .csv (coluna A = nome, coluna B = CPF; cabeçalho opcional; máx. 5 MB e 2000 linhas). " +
                "CPFs já presentes na base são ignorados; linhas inválidas são relatadas. O pendente é concluído quando a pessoa se cadastra.")
            .Produces<ImportCollaboratorsResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
