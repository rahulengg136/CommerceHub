namespace CartService.Interfaces;

public interface IProductCatalogClient
{
    Task<ProductPriceResult> GetProductPriceAsync(Guid productId, CancellationToken cancellationToken = default);
}