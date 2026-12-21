using ProductService.DTOs;

namespace ProductService.Interfaces;

public interface IInventoryServiceClient
{
    Task<InventorySummaryDto> GetStockAsync(Guid productId, CancellationToken cancellationToken = default);
}