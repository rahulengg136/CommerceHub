namespace CommerceHub.Contracts.DTOs.Orders;

public sealed class CheckoutRequest
{
    public string? IdempotencyKey { get; set; }

    public string Currency { get; set; } = "USD";
}