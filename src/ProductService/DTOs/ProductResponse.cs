namespace ProductService.DTOs;

public sealed class ProductResponse
{
    public Guid ProductId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string? Summary { get; set; }

    public bool IsActive { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public ProductDetailsSummaryDto? Details { get; set; }

    public InventorySummaryDto? Stock { get; set; }
}