using System.Collections.Concurrent;
using InventoryService.Interfaces;
using InventoryService.Models;

namespace InventoryService.Infrastructure;

public sealed class InMemoryInventoryStore : IInventoryStore
{
    private readonly ConcurrentDictionary<Guid, InventoryItem> _inventory = new();

    public bool TryAdd(InventoryItem item) => _inventory.TryAdd(item.ProductId, item);

    public bool TryGet(Guid productId, out InventoryItem? item) =>
        _inventory.TryGetValue(productId, out item);

    public IReadOnlyList<InventoryItem> GetAll() =>
        _inventory.Values.OrderBy(i => i.ProductId).ToList();

    public bool TrySetQuantity(Guid productId, int quantity, out InventoryItem? updated, out string? error)
    {
        updated = null;
        error = null;

        if (quantity < 0)
        {
            error = "Quantity cannot be negative.";
            return false;
        }

        while (_inventory.TryGetValue(productId, out var existing))
        {
            if (quantity < existing.QuantityReserved)
            {
                error =
                    $"Quantity on hand ({quantity}) cannot be less than reserved quantity ({existing.QuantityReserved}).";
                return false;
            }

            var candidate = Clone(existing);
            candidate.QuantityOnHand = quantity;
            candidate.UpdatedAt = DateTimeOffset.UtcNow;

            if (_inventory.TryUpdate(productId, candidate, existing))
            {
                updated = candidate;
                return true;
            }
        }

        return false;
    }

    public bool TryReduceQuantity(Guid productId, int quantity, out InventoryItem? updated, out string? error)
    {
        updated = null;
        error = null;

        if (quantity <= 0)
        {
            error = "Reduction quantity must be greater than zero.";
            return false;
        }

        while (_inventory.TryGetValue(productId, out var existing))
        {
            var available = existing.QuantityOnHand - existing.QuantityReserved;
            if (quantity > available)
            {
                error = $"Cannot reduce by {quantity}. Only {available} units are available.";
                return false;
            }

            var candidate = Clone(existing);
            candidate.QuantityOnHand -= quantity;
            candidate.UpdatedAt = DateTimeOffset.UtcNow;

            if (_inventory.TryUpdate(productId, candidate, existing))
            {
                updated = candidate;
                return true;
            }
        }

        return false;
    }

    public bool TryRemove(Guid productId, out InventoryItem? removed) =>
        _inventory.TryRemove(productId, out removed);

    private static InventoryItem Clone(InventoryItem source) =>
        new()
        {
            ProductId = source.ProductId,
            QuantityOnHand = source.QuantityOnHand,
            QuantityReserved = source.QuantityReserved,
            CreatedAt = source.CreatedAt,
            UpdatedAt = source.UpdatedAt,
        };
}