using System.Net;
using System.Net.Http.Json;
using ProductService.DTOs;
using ProductService.Interfaces;

namespace ProductService.Infrastructure.Clients;

public sealed class InventoryServiceClient : IInventoryServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<InventoryServiceClient> _logger;

    public InventoryServiceClient(IHttpClientFactory httpClientFactory, ILogger<InventoryServiceClient> logger)
    {
        _httpClient = httpClientFactory.CreateClient(HttpClientNames.InventoryService);
        _logger = logger;
    }

    public async Task<InventorySummaryDto> GetStockAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync(
                $"api/inventory/{productId}",
                cancellationToken);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new InventorySummaryDto { FetchStatus = DownstreamFetchStatus.NotFound };
            }

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Inventory Service returned {StatusCode} for product {ProductId}",
                    (int)response.StatusCode,
                    productId);
                return new InventorySummaryDto { FetchStatus = DownstreamFetchStatus.Unavailable };
            }

            var remote = await response.Content.ReadFromJsonAsync<InventoryRemoteDto>(cancellationToken);
            if (remote is null)
            {
                return new InventorySummaryDto { FetchStatus = DownstreamFetchStatus.Unavailable };
            }

            return new InventorySummaryDto
            {
                QuantityOnHand = remote.QuantityOnHand,
                QuantityAvailable = remote.QuantityAvailable,
                FetchStatus = DownstreamFetchStatus.Ok,
            };
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning(ex, "Timeout calling Inventory Service for product {ProductId}", productId);
            return new InventorySummaryDto { FetchStatus = DownstreamFetchStatus.Unavailable };
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "HTTP error calling Inventory Service for product {ProductId}", productId);
            return new InventorySummaryDto { FetchStatus = DownstreamFetchStatus.Unavailable };
        }
    }
}