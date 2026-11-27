using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Common.Text;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Http;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.ExportEventStaff;

/// <summary>
/// Exporta o evento completo para .xlsx: planilha "Colaboradores" (todos, na ordem da listagem) e "Resumo" (dados e totais do evento).
/// Volume esperado de centenas de linhas por evento: geração em memória é suficiente.
/// </summary>
public sealed class ExportEventStaffQueryHandler(AppDbContext dbContext, ILogger<ExportEventStaffQueryHandler> logger)
{
    private const string XlsxContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private static readonly Dictionary<string, string> AttendanceLabels = new()
    {
        ["Pending"] = "Pendente",
        ["Present"] = "Presente",
        ["Absent"] = "Ausente",
    };

    /// <summary>Gera a planilha ou 404 se o evento não existir.</summary>
    public async Task<Result<FileDownload>> HandleAsync(Guid eventId, CancellationToken cancellationToken)
    {
        var summary = await EventResponse.FindAsync(dbContext, eventId, cancellationToken);
        if (summary is null)
            return Result<FileDownload>.Failure(EventMessages.EventNotFound, 404);

        var members = await EventStaffMemberResponse.Project(EventStaffMemberResponse.OrderForListing(EventStaffMemberResponse.Join(
                dbContext.EventStaffMembers.AsNoTracking().Where(s => s.EventId == eventId),
                dbContext.StaffRoles.AsNoTracking(), dbContext.EventRooms.AsNoTracking(), dbContext.TenantCollaborators.AsNoTracking())))
            .ToListAsync(cancellationToken);

        using var workbook = new XLWorkbook();
        WriteStaffSheet(workbook.AddWorksheet("Colaboradores"), members);
        WriteSummarySheet(workbook.AddWorksheet("Resumo"), summary);

        using var output = new MemoryStream();
        workbook.SaveAs(output);
        logger.LogInformation("Exportação do evento {EventId} gerada com {Count} colaboradores", eventId, members.Count);
        return Result<FileDownload>.Success(new FileDownload(output.ToArray(), XlsxContentType, FileName(summary)));
    }

    private static void WriteStaffSheet(IXLWorksheet sheet, IReadOnlyList<EventStaffMemberResponse> members)
    {
        string[] headers = ["Sala", "Nome completo", "CPF", "Função", "Presença", "Alocado", "Observação"];
        for (var column = 0; column < headers.Length; column++)
            sheet.Cell(1, column + 1).Value = headers[column];

        for (var i = 0; i < members.Count; i++)
        {
            var member = members[i];
            var row = i + 2;
            sheet.Cell(row, 1).Value = member.Room ?? string.Empty;
            sheet.Cell(row, 2).Value = member.FullName;
            // Texto (não número) para preservar zeros à esquerda e a máscara.
            sheet.Cell(row, 3).Value = FormatCpf(member.Cpf);
            sheet.Cell(row, 4).Value = member.RoleName ?? "Sem função";
            sheet.Cell(row, 5).Value = AttendanceLabels.GetValueOrDefault(member.Attendance, member.Attendance);
            sheet.Cell(row, 6).Value = member.Allocated ? "Sim" : "Não";
            sheet.Cell(row, 7).Value = member.Notes ?? string.Empty;
        }

        var header = sheet.Range(1, 1, 1, headers.Length);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");
        sheet.SheetView.FreezeRows(1);
        if (members.Count > 0)
            sheet.Range(1, 1, members.Count + 1, headers.Length).SetAutoFilter();
        sheet.Columns(1, headers.Length).AdjustToContents(1, Math.Min(members.Count + 1, 500));
        sheet.Column(7).Width = Math.Min(sheet.Column(7).Width, 60);
    }

    private static void WriteSummarySheet(IXLWorksheet sheet, EventResponse summary)
    {
        (string Label, XLCellValue Value)[] lines =
        [
            ("Evento", summary.Name),
            ("Data", summary.Date.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)),
            ("Local", summary.Location ?? string.Empty),
            ("Colaboradores", summary.StaffCount),
            ("Presentes", summary.PresentCount),
            ("Ausentes", summary.AbsentCount),
            ("Pendentes", summary.PendingCount),
            ("Alocados", summary.AllocatedCount),
            ("Sem função", summary.WithoutRoleCount),
            ("Salas", summary.RoomCount),
        ];
        for (var i = 0; i < lines.Length; i++)
        {
            sheet.Cell(i + 1, 1).Value = lines[i].Label;
            sheet.Cell(i + 1, 1).Style.Font.Bold = true;
            sheet.Cell(i + 1, 2).Value = lines[i].Value;
        }
        sheet.Columns(1, 2).AdjustToContents();
    }

    private static string FormatCpf(string digits) =>
        digits.Length == 11 ? $"{digits[..3]}.{digits[3..6]}.{digits[6..9]}-{digits[9..]}" : digits;

    /// <summary>Nome seguro: "colaboradores-enem-2026-bloco-b-2026-11-08.xlsx".</summary>
    private static string FileName(EventResponse summary)
    {
        var slug = new StringBuilder();
        foreach (var c in SearchText.Normalize(summary.Name).ToLowerInvariant())
            slug.Append(char.IsAsciiLetterOrDigit(c) ? c : '-');
        var compact = string.Join('-', slug.ToString().Split('-', StringSplitOptions.RemoveEmptyEntries));
        if (compact.Length > 60)
            compact = compact[..60].TrimEnd('-');
        return $"colaboradores-{compact}-{summary.Date:yyyy-MM-dd}.xlsx";
    }
}
