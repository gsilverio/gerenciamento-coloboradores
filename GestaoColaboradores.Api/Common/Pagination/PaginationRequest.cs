namespace GestaoColaboradores.Api.Common.Pagination;

/// <summary>
/// Parâmetros de paginação por offset. Concentra default, máximo e normalização para que os endpoints não repitam limites.
/// </summary>
/// <param name="Page">Página solicitada, começando em 1.</param>
/// <param name="PageSize">Quantidade de itens por página.</param>
public sealed record PaginationRequest(int Page = 1, int PageSize = PaginationRequest.DefaultPageSize)
{
    /// <summary>Tamanho padrão da página.</summary>
    public const int DefaultPageSize = 20;

    /// <summary>Tamanho máximo aceito, limitando a materialização por consulta.</summary>
    public const int MaxPageSize = 100;

    /// <summary>Página normalizada (mínimo 1).</summary>
    public int NormalizedPage => Math.Max(1, Page);

    /// <summary>Tamanho normalizado entre 1 e <see cref="MaxPageSize"/>.</summary>
    public int NormalizedPageSize => Math.Clamp(PageSize, 1, MaxPageSize);

    /// <summary>Quantidade de itens a pular na consulta.</summary>
    public int Skip => (NormalizedPage - 1) * NormalizedPageSize;
}
