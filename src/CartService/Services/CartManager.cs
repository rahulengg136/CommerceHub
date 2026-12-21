using CartService.DTOs;
using CartService.Interfaces;
using CartService.Models;

namespace CartService.Services;

public sealed class CartManager : ICartService
{
    private readonly ICartStore _cartStore;
    private readonly IProductCatalogClient _productCatalogClient;

    public CartManager(ICartStore cartStore, IProductCatalogClient productCatalogClient)
    {
        _cartStore = cartStore;
        _productCatalogClient = productCatalogClient;
    }

    public Task<CartResponse> GetCartAsync(Guid customerId, CancellationToken cancellationToken = default) =>
        BuildCartResponseAsync(customerId, cancellationToken);

    public async Task<(bool Success, CartResponse? Cart, string? Error, int StatusCode)> AddItemAsync(
        Guid customerId,
        AddCartItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var priceResult = await _productCatalogClient.GetProductPriceAsync(request.ProductId, cancellationToken);
        if (!priceResult.Success)
        {
            return priceResult.NotFound
                ? (false, null, priceResult.ErrorMessage, StatusCodes.Status404NotFound)
                : (false, null, priceResult.ErrorMessage, StatusCodes.Status502BadGateway);
        }

        var cart = _cartStore.GetOrCreateCart(customerId);
        cart.Items.AddOrUpdate(
            request.ProductId,
            _ => new CartItem
            {
                ProductId = request.ProductId,
                ProductName = priceResult.ProductName!,
                Quantity = request.Quantity,
            },
            (_, existing) =>
            {
                existing.Quantity += request.Quantity;
                existing.ProductName = priceResult.ProductName!;
                return existing;
            });

        cart.UpdatedAt = DateTimeOffset.UtcNow;
        var response = await BuildCartResponseAsync(customerId, cancellationToken);
        return (true, response, null, StatusCodes.Status200OK);
    }

    public async Task<(bool Success, CartResponse? Cart, string? Error, int StatusCode)> UpdateItemAsync(
        Guid customerId,
        Guid productId,
        UpdateCartItemRequest request,
        CancellationToken cancellationToken = default)
    {
        var cart = _cartStore.GetOrCreateCart(customerId);
        if (!cart.Items.ContainsKey(productId))
        {
            return (false, null, $"Product '{productId}' is not in the cart.", StatusCodes.Status404NotFound);
        }

        var priceResult = await _productCatalogClient.GetProductPriceAsync(productId, cancellationToken);
        if (!priceResult.Success)
        {
            return priceResult.NotFound
                ? (false, null, priceResult.ErrorMessage, StatusCodes.Status404NotFound)
                : (false, null, priceResult.ErrorMessage, StatusCodes.Status502BadGateway);
        }

        cart.Items[productId] = new CartItem
        {
            ProductId = productId,
            ProductName = priceResult.ProductName!,
            Quantity = request.Quantity,
        };
        cart.UpdatedAt = DateTimeOffset.UtcNow;

        var response = await BuildCartResponseAsync(customerId, cancellationToken);
        return (true, response, null, StatusCodes.Status200OK);
    }

    public async Task<(bool Success, CartResponse? Cart, string? Error, int StatusCode)> RemoveItemAsync(
        Guid customerId,
        Guid productId,
        CancellationToken cancellationToken = default)
    {
        var cart = _cartStore.GetOrCreateCart(customerId);
        if (!cart.Items.TryRemove(productId, out _))
        {
            return (false, null, $"Product '{productId}' is not in the cart.", StatusCodes.Status404NotFound);
        }

        cart.UpdatedAt = DateTimeOffset.UtcNow;
        var response = await BuildCartResponseAsync(customerId, cancellationToken);
        return (true, response, null, StatusCodes.Status200OK);
    }

    public async Task<CartResponse> ClearCartAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        _cartStore.ClearCart(customerId);
        return await BuildCartResponseAsync(customerId, cancellationToken);
    }

    private async Task<CartResponse> BuildCartResponseAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var cart = _cartStore.GetOrCreateCart(customerId);
        var lines = new List<CartLineItemDto>();
        decimal subtotal = 0;
        var currency = "USD";

        foreach (var item in cart.Items.Values.OrderBy(i => i.ProductName, StringComparer.OrdinalIgnoreCase))
        {
            var price = await _productCatalogClient.GetProductPriceAsync(item.ProductId, cancellationToken);
            var unitPrice = price.Success ? price.UnitPrice : 0;
            if (price.Success)
            {
                currency = price.Currency;
            }

            var lineSubtotal = unitPrice * item.Quantity;
            subtotal += lineSubtotal;
            lines.Add(new CartLineItemDto
            {
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                Quantity = item.Quantity,
                UnitPrice = unitPrice,
                Currency = price.Success ? price.Currency : currency,
                LineSubtotal = lineSubtotal,
            });
        }

        return new CartResponse
        {
            CustomerId = customerId,
            Items = lines,
            Subtotal = subtotal,
            Currency = currency,
            UpdatedAt = cart.UpdatedAt,
        };
    }
}