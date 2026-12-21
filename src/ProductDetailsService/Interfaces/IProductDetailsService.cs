using ProductDetailsService.DTOs;

namespace ProductDetailsService.Interfaces;

public interface IProductDetailsService
{
    Task<ProductDetailsDto?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductDetailsDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<(bool Created, ProductDetailsDto? Detail, string? Error)> CreateAsync(
        CreateProductDetailsRequest request,
        CancellationToken cancellationToken = default);

    Task<(bool Found, ProductDetailsDto? Detail)> UpdateAsync(
        Guid productId,
        UpdateProductDetailsRequest request,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid productId, CancellationToken cancellationToken = default);
}