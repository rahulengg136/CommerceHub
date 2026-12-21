namespace ProductService.DTOs;

public sealed class PaginatedProductsResponse
{
    public IReadOnlyList<ProductResponse> Items { get; set; } = Array.Empty<ProductResponse>();

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages => PageSize > 0 ? (int)Math.Ceiling((double)TotalCount / PageSize) : 0;
}