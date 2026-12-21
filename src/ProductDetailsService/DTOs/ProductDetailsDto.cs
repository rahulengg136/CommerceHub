namespace ProductDetailsService.DTOs;

public sealed class ProductDetailsDto
{
    public Guid ProductId { get; set; }

    public string Size { get; set; } = string.Empty;

    public string Design { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal UnitPrice { get; set; }

    public string Currency { get; set; } = "USD";

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}