using InventoryService.DTOs;

namespace InventoryService.Interfaces;

public interface IInventoryService
{
    Task<(bool Created, InventoryDto? Item, string? Error)> AddAsync(
        AddInventoryRequest request,
        CancellationToken cancellationToken = default);

    Task<(bool Found, InventoryDto? Item, string? Error)> UpdateAsync(
        Guid productId,
        UpdateInventoryRequest request,
        CancellationToken cancellationToken = default);

    Task<(bool Found, InventoryDto? Item, string? Error)> ReduceAsync(
        Guid productId,
        ReduceInventoryRequest request,
        CancellationToken cancellationToken = default);

    Task<InventoryDto?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<InventoryDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<bool> RemoveAsync(Guid productId, CancellationToken cancellationToken = default);
}