using CommerceHub.Contracts.Common;

namespace CommerceHub.Contracts.Models;

public sealed class Order
{
    public Guid OrderId { get; set; }

    public CustomerInfo Customer { get; set; } = new();

    public string Status { get; set; } = OrderStatuses.Placed;

    public IReadOnlyList<OrderItem> Items { get; set; } = Array.Empty<OrderItem>();

    public decimal Subtotal { get; set; }

    public decimal TotalAmount { get; set; }

    public string Currency { get; set; } = "USD";

    public DateTimeOffset PlacedAt { get; set; }
}