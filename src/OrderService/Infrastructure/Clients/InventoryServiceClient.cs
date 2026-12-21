using System.Net;
using System.Net.Http.Json;
using OrderService.Interfaces;

namespace OrderService.Infrastructure.Clients;

public sealed class InventoryServiceClient : IInventoryServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<InventoryServiceClient> _logger;

    public InventoryServiceClient(IHttpClientFactory factory, ILogger<InventoryServiceClient> logger)
    {
        _httpClient = factory.CreateClient(HttpClientNames.InventoryService);
        _logger = logger;
    }

    public async Task<InventorySnapshot?> GetInventoryAsync(Guid productId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"api/inventory/{productId}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var remote = await response.Content.ReadFromJsonAsync<InventoryRemoteDto>(cancellationToken);
            return remote is null
                ? null
                : new InventorySnapshot
                {
                    QuantityOnHand = remote.QuantityOnHand,
                    QuantityAvailable = remote.QuantityAvailable,
                };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Failed to read inventory for product {ProductId}", productId);
            return null;
        }
    }

    public async Task<(bool Success, string? Error)> ReduceStockAsync(
        Guid productId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PostAsJsonAsync(
                $"api/inventory/{productId}/reduce",
                new ReduceInventoryRemoteRequest { Quantity = quantity },
                cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                return (true, null);
            }

            if (response.StatusCode == HttpStatusCode.Conflict)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                return (false, string.IsNullOrWhiteSpace(body) ? "Insufficient stock." : body);
            }

            return (false, $"Inventory Service returned {(int)response.StatusCode}.");
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Failed to reduce inventory for product {ProductId}", productId);
            return (false, "Inventory Service is unavailable.");
        }
    }

    public async Task RestoreStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            return;
        }

        try
        {
            var current = await GetInventoryAsync(productId, cancellationToken);
            if (current is null)
            {
                return;
            }

            var restoredQuantity = current.QuantityOnHand + quantity;
            using var response = await _httpClient.PutAsJsonAsync(
                $"api/inventory/{productId}",
                new UpdateInventoryRemoteRequest { Quantity = restoredQuantity },
                cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Compensation PUT inventory failed for product {ProductId} with status {StatusCode}",
                    productId,
                    (int)response.StatusCode);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Compensation failed for product {ProductId}", productId);
        }
    }
}