using InventoryService.DTOs;
using InventoryService.Interfaces;
using InventoryService.Models;

namespace InventoryService.Services;

public sealed class InventoryManager : IInventoryService
{
    private readonly IInventoryStore _store;

    public InventoryManager(IInventoryStore store)
    {
        _store = store;
    }

    public Task<(bool Created, InventoryDto? Item, string? Error)> AddAsync(
        AddInventoryRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_store.TryGet(request.ProductId, out _))
        {
            return Task.FromResult<(bool, InventoryDto?, string?)>(
                (false, null, $"Inventory already exists for product '{request.ProductId}'."));
        }

        var now = DateTimeOffset.UtcNow;
        var item = new InventoryItem
        {
            ProductId = request.ProductId,
            QuantityOnHand = request.Quantity,
            QuantityReserved = 0,
            CreatedAt = now,
            UpdatedAt = now,
        };

        if (!_store.TryAdd(item))
        {
            return Task.FromResult<(bool, InventoryDto?, string?)>(
                (false, null, $"Inventory already exists for product '{request.ProductId}'."));
        }

        return Task.FromResult<(bool, InventoryDto?, string?)>((true, MapToDto(item), null));
    }

    public Task<(bool Found, InventoryDto? Item, string? Error)> UpdateAsync(
        Guid productId,
        UpdateInventoryRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_store.TrySetQuantity(productId, request.Quantity, out var updated, out var error))
        {
            if (error is not null)
            {
                return Task.FromResult<(bool, InventoryDto?, string?)>((true, null, error));
            }

            return Task.FromResult<(bool, InventoryDto?, string?)>((false, null, null));
        }

        return Task.FromResult<(bool, InventoryDto?, string?)>((true, MapToDto(updated!), null));
    }

    public Task<(bool Found, InventoryDto? Item, string? Error)> ReduceAsync(
        Guid productId,
        ReduceInventoryRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_store.TryReduceQuantity(productId, request.Quantity, out var updated, out var error))
        {
            if (error is not null)
            {
                return Task.FromResult<(bool, InventoryDto?, string?)>((true, null, error));
            }

            return Task.FromResult<(bool, InventoryDto?, string?)>((false, null, null));
        }

        return Task.FromResult<(bool, InventoryDto?, string?)>((true, MapToDto(updated!), null));
    }

    public Task<InventoryDto?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_store.TryGet(productId, out var item) && item is not null
            ? MapToDto(item)
            : null);
    }

    public Task<IReadOnlyList<InventoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<InventoryDto> items = _store.GetAll().Select(MapToDto).ToList();
        return Task.FromResult(items);
    }

    public Task<bool> RemoveAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_store.TryRemove(productId, out _));
    }

    private static InventoryDto MapToDto(InventoryItem item) =>
        new()
        {
            ProductId = item.ProductId,
            QuantityOnHand = item.QuantityOnHand,
            QuantityReserved = item.QuantityReserved,
            QuantityAvailable = item.QuantityAvailable,
            CreatedAt = item.CreatedAt,
            UpdatedAt = item.UpdatedAt,
        };
}