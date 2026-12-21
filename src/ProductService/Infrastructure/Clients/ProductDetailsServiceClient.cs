using System.Net;
using System.Net.Http.Json;
using ProductService.DTOs;
using ProductService.Interfaces;

namespace ProductService.Infrastructure.Clients;

public sealed class ProductDetailsServiceClient : IProductDetailsServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ProductDetailsServiceClient> _logger;

    public ProductDetailsServiceClient(IHttpClientFactory httpClientFactory, ILogger<ProductDetailsServiceClient> logger)
    {
        _httpClient = httpClientFactory.CreateClient(HttpClientNames.ProductDetailsService);
        _logger = logger;
    }

    public async Task<ProductDetailsSummaryDto> GetDetailsAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync(
                $"api/product-details/{productId}",
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new ProductDetailsSummaryDto { FetchStatus = DownstreamFetchStatus.NotFound };
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Product Details Service returned {StatusCode} for product {ProductId}",
                    (int)response.StatusCode,
                    productId);
                return new ProductDetailsSummaryDto { FetchStatus = DownstreamFetchStatus.Unavailable };
            }

            var remote = await response.Content.ReadFromJsonAsync<ProductDetailsRemoteDto>(cancellationToken);
            if (remote is null)
            {
                return new ProductDetailsSummaryDto { FetchStatus = DownstreamFetchStatus.Unavailable };
            }

            return new ProductDetailsSummaryDto
            {
                Size = remote.Size,
                Design = remote.Design,
                Description = remote.Description,
                UnitPrice = remote.UnitPrice,
                Currency = remote.Currency,
                FetchStatus = DownstreamFetchStatus.Ok,
            };
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout calling Product Details Service for product {ProductId}", productId);
            return new ProductDetailsSummaryDto { FetchStatus = DownstreamFetchStatus.Unavailable };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "HTTP error calling Product Details Service for product {ProductId}", productId);
            return new ProductDetailsSummaryDto { FetchStatus = DownstreamFetchStatus.Unavailable };
        }
    }
}