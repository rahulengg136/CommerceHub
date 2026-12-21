using ProductService.DTOs;
using ProductService.Infrastructure.Clients;
using ProductService.Interfaces;
using ProductService.Models;

namespace ProductService.Services;

public sealed class ProductCatalogService : IProductCatalogService
{
    private readonly IProductCatalogStore _store;
    private readonly IProductDetailsServiceClient _productDetailsClient;
    private readonly IInventoryServiceClient _inventoryClient;

    public ProductCatalogService(
        IProductCatalogStore store,
        IProductDetailsServiceClient productDetailsClient,
        IInventoryServiceClient inventoryClient)
    {
        _store = store;
        _productDetailsClient = productDetailsClient;
        _inventoryClient = inventoryClient;
    }

    public Task<(bool Created, ProductResponse? Product)> CreateAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var now = DateTimeOffset.UtcNow;
        var product = new Product
        {
            ProductId = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Category = request.Category.Trim(),
            Summary = string.IsNullOrWhiteSpace(request.Summary) ? null : request.Summary.Trim(),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };

        if (!_store.TryAdd(product))
        {
            return Task.FromResult<(bool, ProductResponse?)>((false, null));
        }

        var response = MapBasic(product);
        return Task.FromResult<(bool, ProductResponse?)>((true, response));
    }

    public Task<bool> DeleteAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_store.TryRemove(productId, out _));
    }

    public async Task<ProductResponse?> GetByIdAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_store.TryGet(productId, out var product) || product is null)
        {
            return null;
        }

        return await EnrichAsync(product, cancellationToken);
    }

    public async Task<PaginatedProductsResponse> GetPagedAsync(
        int page,
        int pageSize,
        bool activeOnly,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var query = _store.GetAll().AsEnumerable();
        if (activeOnly)
        {
            query = query.Where(p => p.IsActive);
        }

        var all = query.ToList();
        var total = all.Count;
        var skip = (page - 1) * pageSize;
        var pageItems = all.Skip(skip).Take(pageSize).ToList();

        var enrichmentTasks = pageItems.Select(p => EnrichAsync(p, cancellationToken));
        var items = await Task.WhenAll(enrichmentTasks);

        return new PaginatedProductsResponse
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = total,
        };
    }

    private async Task<ProductResponse> EnrichAsync(Product product, CancellationToken cancellationToken)
    {
        var detailsTask = _productDetailsClient.GetDetailsAsync(product.ProductId, cancellationToken);
        var stockTask = _inventoryClient.GetStockAsync(product.ProductId, cancellationToken);
        await Task.WhenAll(detailsTask, stockTask);

        var details = await detailsTask;
        var stock = await stockTask;

        var response = MapBasic(product);
        response.Details = details.FetchStatus == DownstreamFetchStatus.NotFound ? null : details;
        response.Stock = stock.FetchStatus == DownstreamFetchStatus.NotFound ? null : stock;
        return response;
    }

    private static ProductResponse MapBasic(Product product) =>
        new()
        {
            ProductId = product.ProductId,
            Name = product.Name,
            Category = product.Category,
            Summary = product.Summary,
            IsActive = product.IsActive,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt,
        };
}