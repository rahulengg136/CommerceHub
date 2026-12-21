using ProductService.DTOs;

namespace ProductService.Interfaces;

public interface IProductCatalogService
{
    Task<(bool Created, ProductResponse? Product)> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid productId, CancellationToken cancellationToken = default);

    Task<ProductResponse?> GetByIdAsync(Guid productId, CancellationToken cancellationToken = default);

    Task<PaginatedProductsResponse> GetPagedAsync(
        int page,
        int pageSize,
        bool activeOnly,
        CancellationToken cancellationToken = default);
}