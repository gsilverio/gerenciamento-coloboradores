using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventStaff.ImportEventStaff;

/// <summary>Rota de importação de colaboradores.</summary>
public static class ImportEventStaffEndpoints
{
    /// <summary>POST /api/v1/events/{eventId}/staff/import (multipart/form-data, campo <c>file</c>).</summary>
    public static RouteGroupBuilder MapImportEventStaffEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/events/{eventId:guid}/staff/import", async (Guid eventId, IFormFile? file, ImportEventStaffCommandHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, file, ct)).ToHttpResult())
            // API sem cookies/autenticação nesta etapa: não há sessão a proteger com antiforgery.
            .DisableAntiforgery()
            .Accepts<IFormFile>("multipart/form-data")
            .WithName("ImportEventStaff")
            .WithTags("Colaboradores do evento")
            .WithSummary("Importar colaboradores de planilha")
            .WithDescription("Pré-cadastra colaboradores a partir de .xlsx ou .csv (coluna A = nome, coluna B = CPF; cabeçalho opcional; máx. 5 MB e 2000 linhas). " +
                "Colaboradores entram sem função e com presença pendente. CPFs já presentes no evento são ignorados; linhas inválidas são relatadas.")
            .Produces<ImportEventStaffResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        return v1;
    }
}
