namespace OrderService.Infrastructure.Clients;

internal sealed class InventoryRemoteDto
{
    public int QuantityOnHand { get; set; }

    public int QuantityAvailable { get; set; }
}

internal sealed class ReduceInventoryRemoteRequest
{
    public int Quantity { get; set; }
}

internal sealed class UpdateInventoryRemoteRequest
{
    public int Quantity { get; set; }
}