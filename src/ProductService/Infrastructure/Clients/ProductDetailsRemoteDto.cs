namespace ProductService.Infrastructure.Clients;

/// <summary>JSON shape returned by Product Details Service.</summary>
internal sealed class ProductDetailsRemoteDto
{
    public Guid ProductId { get; set; }

    public string Size { get; set; } = string.Empty;

    public string Design { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal UnitPrice { get; set; }

    public string Currency { get; set; } = "USD";
}