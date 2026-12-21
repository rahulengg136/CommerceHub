namespace OrderService.Interfaces;

public interface IInventoryServiceClient
{
    Task<InventorySnapshot?> GetInventoryAsync(Guid productId, CancellationToken cancellationToken = default);

    Task<(bool Success, string? Error)> ReduceStockAsync(
        Guid productId,
        int quantity,
        CancellationToken cancellationToken = default);

    Task RestoreStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default);
}

public sealed class InventorySnapshot
{
    public int QuantityAvailable { get; init; }

    public int QuantityOnHand { get; init; }
}