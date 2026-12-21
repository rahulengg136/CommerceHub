using System.Net;
using System.Net.Http.Json;
using OrderService.Interfaces;

namespace OrderService.Infrastructure.Clients;

public sealed class CartServiceClient : ICartServiceClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CartServiceClient> _logger;

    public CartServiceClient(IHttpClientFactory factory, ILogger<CartServiceClient> logger)
    {
        _httpClient = factory.CreateClient(HttpClientNames.CartService);
        _logger = logger;
    }

    public async Task<CartSnapshot?> GetCartAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.GetAsync($"api/cart/{customerId}", cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return new CartSnapshot { CustomerId = customerId, Items = Array.Empty<CartLineSnapshot>() };
            }

            response.EnsureSuccessStatusCode();
            var remote = await response.Content.ReadFromJsonAsync<CartRemoteDto>(cancellationToken);
            if (remote is null)
            {
                return null;
            }

            return new CartSnapshot
            {
                CustomerId = remote.CustomerId,
                Subtotal = remote.Subtotal,
                Currency = remote.Currency,
                Items = remote.Items?.Select(i => new CartLineSnapshot
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Quantity = i.Quantity,
                    UnitPrice = i.UnitPrice,
                    LineSubtotal = i.LineSubtotal,
                    Currency = i.Currency,
                }).ToList() ?? [],
            };
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Failed to retrieve cart for customer {CustomerId}", customerId);
            return null;
        }
    }

    public async Task<bool> ClearCartAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.DeleteAsync($"api/cart/{customerId}", cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Failed to clear cart for customer {CustomerId}", customerId);
            return false;
        }
    }
}