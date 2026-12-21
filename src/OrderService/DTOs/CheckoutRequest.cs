namespace OrderService.DTOs;

public sealed class CheckoutRequest
{
    public string? IdempotencyKey { get; set; }
}