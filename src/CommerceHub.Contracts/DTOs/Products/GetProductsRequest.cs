namespace CommerceHub.Contracts.DTOs.Products;

public sealed class GetProductsRequest
{
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;

    public bool? ActiveOnly { get; set; } = true;
}