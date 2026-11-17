using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Events;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Features.Events.Shared;
using GestaoColaboradores.Api.Features.EventStaff.Shared;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.EventStaff.ImportEventStaff;

/// <summary>Linha não importada e o motivo.</summary>
/// <param name="Row">Número da linha no arquivo.</param>
/// <param name="Name">Nome lido (para localizar a linha).</param>
/// <param name="Reason">Motivo em pt-BR.</param>
public sealed record ImportIssue(int Row, string? Name, string Reason);

/// <summary>Resultado da importação.</summary>
/// <param name="Imported">Colaboradores pré-cadastrados (sem função, presença pendente).</param>
/// <param name="Skipped">Linhas ignoradas (CPF já no evento ou repetido no arquivo).</param>
/// <param name="Invalid">Linhas rejeitadas por dados inválidos.</param>
/// <param name="Issues">Detalhe das linhas ignoradas ou rejeitadas.</param>
public sealed record ImportEventStaffResponse(int Imported, int Skipped, int Invalid, IReadOnlyList<ImportIssue> Issues);

/// <summary>
/// Pré-cadastra colaboradores a partir de planilha (.xlsx ou .csv; coluna A = nome, coluna B = CPF).
/// Linhas válidas são gravadas juntas; inválidas e repetidas são relatadas sem interromper a importação.
/// A função fica vazia para ser atribuída depois.
/// </summary>
public sealed class ImportEventStaffCommandHandler(AppDbContext dbContext, ITenantContext tenantContext, TimeProvider clock, ILogger<ImportEventStaffCommandHandler> logger)
{
    /// <summary>Tamanho máximo do arquivo.</summary>
    public const long MaxFileBytes = 5 * 1024 * 1024;

    /// <summary>Lê o arquivo e grava as linhas válidas.</summary>
    public async Task<Result<ImportEventStaffResponse>> HandleAsync(Guid eventId, IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return Result<ImportEventStaffResponse>.Failure("Envie um arquivo .xlsx ou .csv.", 400);
        if (!StaffSpreadsheetReader.IsSupported(file.FileName))
            return Result<ImportEventStaffResponse>.Failure("Formato não suportado. Envie um arquivo .xlsx ou .csv.", 400);
        if (file.Length > MaxFileBytes)
            return Result<ImportEventStaffResponse>.Failure("O arquivo deve ter no máximo 5 MB.", 400);
        if (!await dbContext.Events.AnyAsync(e => e.Id == eventId, cancellationToken))
            return Result<ImportEventStaffResponse>.Failure(EventMessages.EventNotFound, 404);

        IReadOnlyList<SpreadsheetStaffRow> rows;
        try
        {
            await using var stream = file.OpenReadStream();
            rows = StaffSpreadsheetReader.Read(stream, file.FileName);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or ArgumentException or InvalidOperationException or FormatException)
        {
            logger.LogWarning("Arquivo de importação ilegível no evento {EventId}: {FailureType}", eventId, exception.GetType().Name);
            return Result<ImportEventStaffResponse>.Failure("Não foi possível ler o arquivo. Verifique se é uma planilha .xlsx ou um .csv válido.", 400);
        }

        if (rows.Count == 0)
            return Result<ImportEventStaffResponse>.Failure("O arquivo não tem linhas com nome e CPF.", 400);
        if (rows.Count > StaffSpreadsheetReader.MaxDataRows)
            return Result<ImportEventStaffResponse>.Failure($"O arquivo excede o limite de {StaffSpreadsheetReader.MaxDataRows} linhas.", 400);

        var existingCpfs = (await dbContext.EventStaffMembers.AsNoTracking()
                .Where(s => s.EventId == eventId)
                .Select(s => s.Cpf)
                .ToListAsync(cancellationToken))
            .Select(c => c.Value)
            .ToHashSet();

        var now = clock.GetUtcNow();
        var issues = new List<ImportIssue>();
        int imported = 0, skipped = 0, invalid = 0;
        foreach (var row in rows)
        {
            var cpf = RecoverLeadingZeros(row.Cpf);
            var created = EventStaffMember.Create(tenantContext.RequireTenantId(), eventId, new StaffAssignmentData(row.Name, cpf, null, null, null), now);
            if (!created.IsSuccess)
            {
                invalid++;
                issues.Add(new ImportIssue(row.Row, row.Name?.Trim(), created.ErrorMessage!));
                continue;
            }

            var member = created.Value;
            if (!existingCpfs.Add(member.Cpf.Value))
            {
                skipped++;
                issues.Add(new ImportIssue(row.Row, member.FullName, "CPF já cadastrado neste evento ou repetido no arquivo."));
                continue;
            }

            dbContext.EventStaffMembers.Add(member);
            imported++;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            // Outro cadastro concorrente incluiu um dos CPFs entre a leitura e a gravação: nada foi gravado.
            return Result<ImportEventStaffResponse>.Failure("Outro cadastro alterou este evento durante a importação. Envie o arquivo novamente.", 409);
        }

        logger.LogInformation("Importação no evento {EventId}: {Imported} importados, {Skipped} ignorados, {Invalid} inválidos",
            eventId, imported, skipped, invalid);
        return Result<ImportEventStaffResponse>.Success(new ImportEventStaffResponse(imported, skipped, invalid, issues));
    }

    /// <summary>
    /// CPF numérico perde zeros à esquerda em planilhas (ex.: 8162259155). Recompõe para 11 dígitos quando há 9 ou 10;
    /// os dígitos verificadores continuam sendo validados pelo domínio.
    /// </summary>
    private static string? RecoverLeadingZeros(string? cpf)
    {
        if (cpf is null)
            return null;
        var trimmed = cpf.Trim();
        return trimmed.All(char.IsDigit) && trimmed.Length is 9 or 10 ? trimmed.PadLeft(Cpf.Length, '0') : trimmed;
    }
}
