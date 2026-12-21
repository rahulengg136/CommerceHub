using ProductDetailsService.Models;

namespace ProductDetailsService.Interfaces;

public interface IProductDetailsStore
{
    bool TryAdd(ProductDetail detail);

    bool TryGet(Guid productId, out ProductDetail? detail);

    IReadOnlyList<ProductDetail> GetAll();

    bool TryUpdate(Guid productId, Func<ProductDetail, ProductDetail> updateFactory, out ProductDetail? updated);

    bool TryRemove(Guid productId, out ProductDetail? removed);
}