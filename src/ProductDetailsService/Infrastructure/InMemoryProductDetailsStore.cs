using System.Collections.Concurrent;
using ProductDetailsService.Interfaces;
using ProductDetailsService.Models;

namespace ProductDetailsService.Infrastructure;

public sealed class InMemoryProductDetailsStore : IProductDetailsStore
{
    private readonly ConcurrentDictionary<Guid, ProductDetail> _details = new();

    public bool TryAdd(ProductDetail detail) => _details.TryAdd(detail.ProductId, detail);

    public bool TryGet(Guid productId, out ProductDetail? detail) =>
        _details.TryGetValue(productId, out detail);

    public IReadOnlyList<ProductDetail> GetAll() => _details.Values.OrderBy(d => d.ProductId).ToList();

    public bool TryUpdate(Guid productId, Func<ProductDetail, ProductDetail> updateFactory, out ProductDetail? updated)
    {
        updated = null;
        while (_details.TryGetValue(productId, out var existing))
        {
            var candidate = updateFactory(existing);
            if (_details.TryUpdate(productId, candidate, existing))
            {
                updated = candidate;
                return true;
            }
        }

        return false;
    }

    public bool TryRemove(Guid productId, out ProductDetail? removed) =>
        _details.TryRemove(productId, out removed);
}