namespace ProductService.DTOs;

public sealed class InventorySummaryDto
{
    public int QuantityOnHand { get; set; }

    public int QuantityAvailable { get; set; }

    /// <summary>Ok, NotFound, or Unavailable when downstream could not be reached.</summary>
    public string FetchStatus { get; set; } = "Ok";
}