using ProductDetailsService.DTOs;
using ProductDetailsService.Interfaces;
using ProductDetailsService.Models;

namespace ProductDetailsService.Services;

public sealed class ProductDetailsManager : IProductDetailsService
{
    private readonly IProductDetailsStore _store;

    public ProductDetailsManager(IProductDetailsStore store)
    {
        _store = store;
    }

    public Task<ProductDetailsDto?> GetByProductIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_store.TryGet(productId, out var detail) && detail is not null
            ? MapToDto(detail)
            : null);
    }

    public Task<IReadOnlyList<ProductDetailsDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<ProductDetailsDto> items = _store.GetAll().Select(MapToDto).ToList();
        return Task.FromResult(items);
    }

    public Task<(bool Created, ProductDetailsDto? Detail, string? Error)> CreateAsync(
        CreateProductDetailsRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_store.TryGet(request.ProductId, out _))
        {
            return Task.FromResult<(bool, ProductDetailsDto?, string?)>(
                (false, null, $"Product details already exist for product '{request.ProductId}'."));
        }

        var now = DateTimeOffset.UtcNow;
        var entity = new ProductDetail
        {
            ProductId = request.ProductId,
            Size = request.Size.Trim(),
            Design = request.Design.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            UnitPrice = request.UnitPrice,
            Currency = request.Currency.Trim().ToUpperInvariant(),
            CreatedAt = now,
            UpdatedAt = now,
        };

        if (!_store.TryAdd(entity))
        {
            return Task.FromResult<(bool, ProductDetailsDto?, string?)>(
                (false, null, $"Product details already exist for product '{request.ProductId}'."));
        }

        return Task.FromResult<(bool, ProductDetailsDto?, string?)>((true, MapToDto(entity), null));
    }

    public Task<(bool Found, ProductDetailsDto? Detail)> UpdateAsync(
        Guid productId,
        UpdateProductDetailsRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_store.TryUpdate(
                productId,
                existing =>
                {
                    var now = DateTimeOffset.UtcNow;
                    existing.Size = request.Size.Trim();
                    existing.Design = request.Design.Trim();
                    existing.Description = string.IsNullOrWhiteSpace(request.Description)
                        ? null
                        : request.Description.Trim();
                    existing.UnitPrice = request.UnitPrice;
                    existing.Currency = request.Currency.Trim().ToUpperInvariant();
                    existing.UpdatedAt = now;
                    return existing;
                },
                out var updated))
        {
            return Task.FromResult<(bool, ProductDetailsDto?)>((false, null));
        }

        return Task.FromResult<(bool, ProductDetailsDto?)>((true, MapToDto(updated!)));
    }

    public Task<bool> DeleteAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_store.TryRemove(productId, out _));
    }

    private static ProductDetailsDto MapToDto(ProductDetail detail) =>
        new()
        {
            ProductId = detail.ProductId,
            Size = detail.Size,
            Design = detail.Design,
            Description = detail.Description,
            UnitPrice = detail.UnitPrice,
            Currency = detail.Currency,
            CreatedAt = detail.CreatedAt,
            UpdatedAt = detail.UpdatedAt,
        };
}