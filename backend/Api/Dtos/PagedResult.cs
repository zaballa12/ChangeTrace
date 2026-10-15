namespace AgenteDocumentacao.Api.Dtos;

/// <summary>Pagina de resultados de uma listagem.</summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalItems)
{
    public int TotalPages => (int)Math.Ceiling(TotalItems / (double)PageSize);
}
