using System.Globalization;
using System.Text;
using ClosedXML.Excel;

namespace GestaoColaboradores.Api.Features.Collaborators.ImportCollaborators;

/// <summary>Linha lida do arquivo: coluna A = nome, coluna B = CPF. <paramref name="Row"/> é o número da linha no arquivo (1-based).</summary>
/// <param name="Row">Número da linha no arquivo.</param>
/// <param name="Name">Nome (coluna A).</param>
/// <param name="Cpf">CPF (coluna B) como texto, já recuperando zeros à esquerda de células numéricas.</param>
public sealed record SpreadsheetCollaboratorRow(int Row, string? Name, string? Cpf);

/// <summary>
/// Leitura de planilhas de pré-cadastro (.xlsx ou .csv). Lê somente as colunas A e B da primeira planilha
/// e ignora o cabeçalho quando a primeira linha não contém dígitos na coluna de CPF.
/// </summary>
internal static class CollaboratorSpreadsheetReader
{
    internal const int MaxDataRows = 2000;

    /// <summary>Formatos aceitos, identificados pela extensão do arquivo.</summary>
    internal static bool IsSupported(string fileName) =>
        Path.GetExtension(fileName).ToLowerInvariant() is ".xlsx" or ".csv";

    internal static IReadOnlyList<SpreadsheetCollaboratorRow> Read(Stream content, string fileName)
    {
        var rows = Path.GetExtension(fileName).Equals(".csv", StringComparison.OrdinalIgnoreCase)
            ? ReadCsv(content)
            : ReadXlsx(content);

        var meaningful = rows.Where(r => !string.IsNullOrWhiteSpace(r.Name) || !string.IsNullOrWhiteSpace(r.Cpf)).ToList();
        if (meaningful.Count > 0 && IsHeader(meaningful[0]))
            meaningful.RemoveAt(0);
        return meaningful;
    }

    /// <summary>Cabeçalho: sem dígitos no CPF e com rótulo reconhecível (ex.: "NOME COMPLETO" / "CPF").</summary>
    private static bool IsHeader(SpreadsheetCollaboratorRow row)
    {
        var cpfHasDigits = row.Cpf?.Any(char.IsDigit) ?? false;
        var labels = $"{row.Name} {row.Cpf}";
        return !cpfHasDigits
            && (labels.Contains("nome", StringComparison.OrdinalIgnoreCase) || labels.Contains("cpf", StringComparison.OrdinalIgnoreCase));
    }

    private static List<SpreadsheetCollaboratorRow> ReadXlsx(Stream content)
    {
        using var workbook = new XLWorkbook(content);
        var sheet = workbook.Worksheets.First();
        var rows = new List<SpreadsheetCollaboratorRow>();
        foreach (var row in sheet.RowsUsed())
        {
            rows.Add(new SpreadsheetCollaboratorRow(row.RowNumber(), CellText(row.Cell(1)), CellText(row.Cell(2))));
            if (rows.Count > MaxDataRows + 1)
                break;
        }
        return rows;
    }

    private static string? CellText(IXLCell cell)
    {
        if (cell.IsEmpty())
            return null;
        // CPF digitado como número perde zeros à esquerda; preserva os dígitos inteiros para recompor depois.
        if (cell.DataType == XLDataType.Number)
            return Math.Round(cell.GetDouble()).ToString("0", CultureInfo.InvariantCulture);
        return cell.GetFormattedString();
    }

    private static List<SpreadsheetCollaboratorRow> ReadCsv(Stream content)
    {
        using var buffer = new MemoryStream();
        content.CopyTo(buffer);
        var text = Decode(buffer.ToArray());
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var delimiter = lines.FirstOrDefault(l => l.Length > 0) is { } first && first.Contains(';') ? ';' : ',';

        var rows = new List<SpreadsheetCollaboratorRow>();
        for (var i = 0; i < lines.Length && rows.Count <= MaxDataRows + 1; i++)
        {
            if (lines[i].Length == 0)
                continue;
            var fields = SplitCsvLine(lines[i], delimiter);
            rows.Add(new SpreadsheetCollaboratorRow(i + 1, fields.ElementAtOrDefault(0), fields.ElementAtOrDefault(1)));
        }
        return rows;
    }

    /// <summary>UTF-8 (com ou sem BOM); se inválido, Latin-1 (CSV salvo pelo Excel em Windows pt-BR).</summary>
    private static string Decode(byte[] bytes)
    {
        try
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(bytes).TrimStart('﻿');
        }
        catch (DecoderFallbackException)
        {
            return Encoding.Latin1.GetString(bytes);
        }
    }

    /// <summary>Separa uma linha CSV respeitando campos entre aspas e aspas duplicadas.</summary>
    private static List<string> SplitCsvLine(string line, char delimiter)
    {
        var fields = new List<string>();
        var current = new StringBuilder();
        var quoted = false;
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"')
                {
                    current.Append('"');
                    i++;
                }
                else if (c == '"')
                    quoted = false;
                else
                    current.Append(c);
            }
            else if (c == '"')
                quoted = true;
            else if (c == delimiter)
            {
                fields.Add(current.ToString());
                current.Clear();
            }
            else
                current.Append(c);
        }
        fields.Add(current.ToString());
        return fields;
    }
}
