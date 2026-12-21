using System.Net;
using System.Net.Http.Json;
using CartService.Interfaces;

namespace CartService.Infrastructure.Clients;

public sealed class ProductCatalogClient : IProductCatalogClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ProductCatalogClient> _logger;

    public ProductCatalogClient(IHttpClientFactory httpClientFactory, ILogger<ProductCatalogClient> logger)
    {
        _httpClient = httpClientFactory.CreateClient(HttpClientNames.ProductService);
        _logger = logger;
    }

    public async Task<ProductPriceResult> GetProductPriceAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"api/products/{productId}", cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return ProductPriceResult.Missing();
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Product Service returned {StatusCode} for product {ProductId}",
                    (int)response.StatusCode,
                    productId);
                return ProductPriceResult.ServiceUnavailable();
            }

            var product = await response.Content.ReadFromJsonAsync<ProductRemoteDto>(cancellationToken);
            if (product is null)
            {
                return ProductPriceResult.ServiceUnavailable();
            }

            if (!product.IsActive)
            {
                return ProductPriceResult.Inactive();
            }

            if (product.Details is null || product.Details.FetchStatus != "Ok")
            {
                return ProductPriceResult.NoPrice();
            }

            return ProductPriceResult.Found(product.Name, product.Details.UnitPrice, product.Details.Currency);
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout calling Product Service for product {ProductId}", productId);
            return ProductPriceResult.ServiceUnavailable("Product Service timed out.");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "HTTP error calling Product Service for product {ProductId}", productId);
            return ProductPriceResult.ServiceUnavailable();
        }
    }
}