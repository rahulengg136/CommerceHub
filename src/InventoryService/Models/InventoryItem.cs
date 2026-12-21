namespace InventoryService.Models;

public sealed class InventoryItem
{
    public Guid ProductId { get; set; }

    public int QuantityOnHand { get; set; }

    public int QuantityReserved { get; set; }

    public int QuantityAvailable => Math.Max(0, QuantityOnHand - QuantityReserved);

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}