using ProductService.DTOs;

namespace ProductService.Interfaces;

public interface IProductDetailsServiceClient
{
    Task<ProductDetailsSummaryDto> GetDetailsAsync(Guid productId, CancellationToken cancellationToken = default);
}