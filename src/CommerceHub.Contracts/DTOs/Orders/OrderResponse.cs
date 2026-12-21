using CommerceHub.Contracts.Common;

namespace CommerceHub.Contracts.DTOs.Orders;

public sealed class OrderResponse
{
    public Guid OrderId { get; set; }

    public CustomerInfo Customer { get; set; } = new();

    public string Status { get; set; } = string.Empty;

    public IReadOnlyList<OrderItemResponse> Items { get; set; } = Array.Empty<OrderItemResponse>();

    public decimal TotalAmount { get; set; }

    public string Currency { get; set; } = "USD";

    public DateTimeOffset PlacedAt { get; set; }
}