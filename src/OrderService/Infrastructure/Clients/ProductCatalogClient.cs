using System.Net;
using System.Net.Http.Json;
using OrderService.Interfaces;

namespace OrderService.Infrastructure.Clients;

public sealed class ProductCatalogClient : IProductCatalogClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ProductCatalogClient> _logger;

    public ProductCatalogClient(IHttpClientFactory factory, ILogger<ProductCatalogClient> logger)
    {
        _httpClient = factory.CreateClient(HttpClientNames.ProductService);
        _logger = logger;
    }

    public async Task<ProductValidationResult> ValidateProductAsync(
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"api/products/{productId}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return ProductValidationResult.Invalid($"Product '{productId}' was not found.", notFound: true);
            }

            if (!response.IsSuccessStatusCode)
            {
                return ProductValidationResult.Invalid("Product Service is unavailable.");
            }

            var product = await response.Content.ReadFromJsonAsync<ProductRemoteDto>(cancellationToken);
            if (product is null)
            {
                return ProductValidationResult.Invalid("Product Service returned an empty response.");
            }

            if (!product.IsActive)
            {
                return ProductValidationResult.Invalid($"Product '{product.Name}' is not active.");
            }

            var size = product.Details?.FetchStatus == "Ok" ? product.Details.Size : null;
            var design = product.Details?.FetchStatus == "Ok" ? product.Details.Design : null;
            return ProductValidationResult.Valid(product.Name, size, design);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Product validation failed for {ProductId}", productId);
            return ProductValidationResult.Invalid("Product Service is unavailable.");
        }
    }
}