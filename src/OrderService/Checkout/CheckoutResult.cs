using OrderService.DTOs;

namespace OrderService.Checkout;

public sealed class CheckoutResult
{
    public bool Success { get; init; }

    public OrderResponse? Order { get; init; }

    public string? ErrorMessage { get; init; }

    public int StatusCode { get; init; }

    public static CheckoutResult Ok(OrderResponse order) =>
        new() { Success = true, Order = order, StatusCode = StatusCodes.Status201Created };

    public static CheckoutResult Fail(string message, int statusCode) =>
        new() { Success = false, ErrorMessage = message, StatusCode = statusCode };
}