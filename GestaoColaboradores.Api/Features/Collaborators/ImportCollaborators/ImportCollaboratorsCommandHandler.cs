using GestaoColaboradores.Api.Common.Results;
using GestaoColaboradores.Api.Domain.Collaborators;
using GestaoColaboradores.Api.Domain.People;
using GestaoColaboradores.Api.Infrastructure.Persistence;
using GestaoColaboradores.Api.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace GestaoColaboradores.Api.Features.Collaborators.ImportCollaborators;

/// <summary>Linha não importada e o motivo.</summary>
/// <param name="Row">Número da linha no arquivo.</param>
/// <param name="Name">Nome lido (para localizar a linha).</param>
/// <param name="Reason">Motivo em pt-BR.</param>
public sealed record ImportIssue(int Row, string? Name, string Reason);

/// <summary>Resultado da importação.</summary>
/// <param name="Imported">Cadastros pendentes criados.</param>
/// <param name="Skipped">Linhas ignoradas (CPF já na base ou repetido no arquivo).</param>
/// <param name="Invalid">Linhas rejeitadas por dados inválidos.</param>
/// <param name="Issues">Detalhe das linhas ignoradas ou rejeitadas.</param>
public sealed record ImportCollaboratorsResponse(int Imported, int Skipped, int Invalid, IReadOnlyList<ImportIssue> Issues);

/// <summary>
/// Inclui cadastros pendentes na base a partir de planilha (.xlsx ou .csv; coluna A = nome, coluna B = CPF).
/// Linhas válidas são gravadas juntas; inválidas e repetidas são relatadas sem interromper a importação.
/// Contato, endereço e aceite ficam para a própria pessoa concluir.
/// </summary>
public sealed class ImportCollaboratorsCommandHandler(AppDbContext dbContext, ITenantContext tenantContext, TimeProvider clock, ILogger<ImportCollaboratorsCommandHandler> logger)
{
    /// <summary>Tamanho máximo do arquivo.</summary>
    public const long MaxFileBytes = 5 * 1024 * 1024;

    /// <summary>Lê o arquivo e grava as linhas válidas.</summary>
    public async Task<Result<ImportCollaboratorsResponse>> HandleAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return Result<ImportCollaboratorsResponse>.Failure("Envie um arquivo .xlsx ou .csv.", 400);
        if (!CollaboratorSpreadsheetReader.IsSupported(file.FileName))
            return Result<ImportCollaboratorsResponse>.Failure("Formato não suportado. Envie um arquivo .xlsx ou .csv.", 400);
        if (file.Length > MaxFileBytes)
            return Result<ImportCollaboratorsResponse>.Failure("O arquivo deve ter no máximo 5 MB.", 400);

        IReadOnlyList<SpreadsheetCollaboratorRow> rows;
        try
        {
            await using var stream = file.OpenReadStream();
            rows = CollaboratorSpreadsheetReader.Read(stream, file.FileName);
        }
        catch (Exception exception) when (exception is InvalidDataException or IOException or ArgumentException or InvalidOperationException or FormatException)
        {
            logger.LogWarning("Arquivo de importação da base ilegível: {FailureType}", exception.GetType().Name);
            return Result<ImportCollaboratorsResponse>.Failure("Não foi possível ler o arquivo. Verifique se é uma planilha .xlsx ou um .csv válido.", 400);
        }

        if (rows.Count == 0)
            return Result<ImportCollaboratorsResponse>.Failure("O arquivo não tem linhas com nome e CPF.", 400);
        if (rows.Count > CollaboratorSpreadsheetReader.MaxDataRows)
            return Result<ImportCollaboratorsResponse>.Failure($"O arquivo excede o limite de {CollaboratorSpreadsheetReader.MaxDataRows} linhas.", 400);

        // Só a base desta empresa: pessoa cadastrada apenas em outra entra como pendente, sem revelar nada.
        var registered = await (
                from link in dbContext.TenantCollaborators.AsNoTracking()
                join c in dbContext.Collaborators.AsNoTracking() on link.CollaboratorId equals c.Id
                select c.Cpf)
            .ToListAsync(cancellationToken);
        var pending = await dbContext.PendingCollaborators.AsNoTracking().Select(p => p.Cpf).ToListAsync(cancellationToken);
        var existingCpfs = registered.Concat(pending).Select(c => c.Value).ToHashSet();

        var now = clock.GetUtcNow();
        var issues = new List<ImportIssue>();
        int imported = 0, skipped = 0, invalid = 0;
        foreach (var row in rows)
        {
            var cpf = RecoverLeadingZeros(row.Cpf);
            var created = PendingCollaborator.Create(tenantContext.RequireTenantId(), row.Name, cpf, now);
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
                issues.Add(new ImportIssue(row.Row, member.FullName, "CPF já está na base ou repetido no arquivo."));
                continue;
            }

            dbContext.PendingCollaborators.Add(member);
            imported++;
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.IsUniqueConstraintViolation())
        {
            // Outro cadastro concorrente incluiu um dos CPFs entre a leitura e a gravação: nada foi gravado.
            return Result<ImportCollaboratorsResponse>.Failure("Outro cadastro alterou a base durante a importação. Envie o arquivo novamente.", 409);
        }

        logger.LogInformation("Importação da base: {Imported} pendentes, {Skipped} ignorados, {Invalid} inválidos",
            imported, skipped, invalid);
        return Result<ImportCollaboratorsResponse>.Success(new ImportCollaboratorsResponse(imported, skipped, invalid, issues));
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
