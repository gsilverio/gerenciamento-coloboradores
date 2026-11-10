using GestaoColaboradores.Api.Infrastructure.Http;

namespace GestaoColaboradores.Api.Features.EventStaff.ExportEventStaff;

/// <summary>Rota de exportação de colaboradores.</summary>
public static class ExportEventStaffEndpoints
{
    /// <summary>GET /api/v1/events/{eventId}/staff/export.</summary>
    public static RouteGroupBuilder MapExportEventStaffEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/events/{eventId:guid}/staff/export", async (Guid eventId, ExportEventStaffQueryHandler handler, CancellationToken ct) =>
                (await handler.HandleAsync(eventId, ct)).ToFileHttpResult())
            .WithName("ExportEventStaff")
            .WithTags("Colaboradores do evento")
            .WithSummary("Exportar colaboradores do evento (.xlsx)")
            .WithDescription("Planilha com todos os colaboradores do evento (sala, nome, CPF, função, presença, alocado, observação) e uma aba de resumo com os totais.")
            .Produces(StatusCodes.Status200OK, contentType: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet")
            .ProducesProblem(StatusCodes.Status404NotFound);
        return v1;
    }
}
