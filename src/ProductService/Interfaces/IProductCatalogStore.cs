using ProductService.Models;

namespace ProductService.Interfaces;

public interface IProductCatalogStore
{
    bool TryAdd(Product product);

    bool TryGet(Guid productId, out Product? product);

    IReadOnlyList<Product> GetAll();

    bool TryRemove(Guid productId, out Product? removed);
}