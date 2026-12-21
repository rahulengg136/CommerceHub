namespace OrderService.Models;

public sealed class Order
{
    public Guid OrderId { get; set; }

    public Guid CustomerId { get; set; }

    public string Status { get; set; } = OrderStatus.Placed;

    public IReadOnlyList<OrderLine> Lines { get; set; } = Array.Empty<OrderLine>();

    public decimal TotalAmount { get; set; }

    public string Currency { get; set; } = "USD";

    public DateTimeOffset PlacedAt { get; set; }
}