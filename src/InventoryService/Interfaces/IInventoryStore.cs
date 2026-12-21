using InventoryService.Models;

namespace InventoryService.Interfaces;

public interface IInventoryStore
{
    bool TryAdd(InventoryItem item);

    bool TryGet(Guid productId, out InventoryItem? item);

    IReadOnlyList<InventoryItem> GetAll();

    bool TrySetQuantity(Guid productId, int quantity, out InventoryItem? updated, out string? error);

    bool TryReduceQuantity(Guid productId, int quantity, out InventoryItem? updated, out string? error);

    bool TryRemove(Guid productId, out InventoryItem? removed);
}