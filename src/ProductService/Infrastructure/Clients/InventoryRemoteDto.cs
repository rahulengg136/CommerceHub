namespace ProductService.Infrastructure.Clients;

/// <summary>JSON shape returned by Inventory Service.</summary>
internal sealed class InventoryRemoteDto
{
    public Guid ProductId { get; set; }

    public int QuantityOnHand { get; set; }

    public int QuantityAvailable { get; set; }
}