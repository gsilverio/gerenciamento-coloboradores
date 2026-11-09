using System.Globalization;
using System.Text;

namespace GestaoColaboradores.Api.Common.Text;

/// <summary>
/// Normalização usada em colunas de busca: sem acentos, maiúsculas invariantes e espaços colapsados.
/// Mantida pelo domínio para que a busca não dependa de funções específicas do provedor de banco.
/// </summary>
public static class SearchText
{
    /// <summary>Normaliza o texto para comparação (ex.: "  Sâmela  de Aguiar" → "SAMELA DE AGUIAR").</summary>
    public static string Normalize(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var previousWasSpace = true;
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                continue;
            if (char.IsWhiteSpace(character))
            {
                if (!previousWasSpace)
                    builder.Append(' ');
                previousWasSpace = true;
                continue;
            }

            builder.Append(char.ToUpperInvariant(character));
            previousWasSpace = false;
        }

        return builder.ToString().TrimEnd().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Remove espaços nas pontas e colapsa espaços internos, preservando caixa e acentos.</summary>
    public static string CollapseSpaces(string value) =>
        string.Join(' ', value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

    /// <summary>Retorna o texto com espaços colapsados ou <c>null</c> quando vazio.</summary>
    public static string? CollapseSpacesOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : CollapseSpaces(value);
}
