namespace ProductService.DTOs;

public sealed class ProductDetailsSummaryDto
{
    public string Size { get; set; } = string.Empty;

    public string Design { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal UnitPrice { get; set; }

    public string Currency { get; set; } = "USD";

    /// <summary>Ok, NotFound, or Unavailable when downstream could not be reached.</summary>
    public string FetchStatus { get; set; } = "Ok";
}