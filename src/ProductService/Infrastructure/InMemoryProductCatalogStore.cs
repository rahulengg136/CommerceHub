using System.Collections.Concurrent;
using ProductService.Interfaces;
using ProductService.Models;

namespace ProductService.Infrastructure;

public sealed class InMemoryProductCatalogStore : IProductCatalogStore
{
    private readonly ConcurrentDictionary<Guid, Product> _products = new();

    public bool TryAdd(Product product) => _products.TryAdd(product.ProductId, product);

    public bool TryGet(Guid productId, out Product? product) =>
        _products.TryGetValue(productId, out product);

    public IReadOnlyList<Product> GetAll() =>
        _products.Values.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();

    public bool TryRemove(Guid productId, out Product? removed) =>
        _products.TryRemove(productId, out removed);
}