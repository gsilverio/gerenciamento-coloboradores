using System.Text.Json.Serialization;

namespace GestaoColaboradores.Api.Common.Pagination;

/// <summary>
/// Envelope único de listagens paginadas. O DTO do item, filtros e ordenação pertencem ao slice.
/// </summary>
/// <typeparam name="T">DTO do item da listagem.</typeparam>
/// <param name="Items">Itens da página atual.</param>
/// <param name="PageNumber">Página retornada, começando em 1 (JSON: <c>page</c>; C# não permite membro com o nome do tipo).</param>
/// <param name="PageSize">Tamanho efetivo da página.</param>
/// <param name="TotalCount">Total de itens do recorte completo (todas as páginas).</param>
public sealed record Page<T>(
    IReadOnlyList<T> Items,
    [property: JsonPropertyName("page")] int PageNumber,
    int PageSize,
    int TotalCount)
{
    /// <summary>Quantidade de páginas do recorte.</summary>
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);

    /// <summary>Indica se existe página anterior.</summary>
    public bool HasPreviousPage => PageNumber > 1;

    /// <summary>Indica se existe página seguinte.</summary>
    public bool HasNextPage => PageNumber < TotalPages;
}
