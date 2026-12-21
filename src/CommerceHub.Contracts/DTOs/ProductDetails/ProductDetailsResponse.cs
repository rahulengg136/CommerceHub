namespace CommerceHub.Contracts.DTOs.ProductDetails;

public sealed class ProductDetailsResponse
{
    public Guid ProductId { get; set; }

    public Guid VariantId { get; set; }

    public string Size { get; set; } = string.Empty;

    public string Design { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal UnitPrice { get; set; }

    public string Currency { get; set; } = "USD";

    public string? Sku { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
}