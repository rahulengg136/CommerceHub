namespace OrderService.DTOs;

public sealed class OrderResponse
{
    public Guid OrderId { get; set; }

    public Guid CustomerId { get; set; }

    public string Status { get; set; } = string.Empty;

    public IReadOnlyList<OrderLineDto> Lines { get; set; } = Array.Empty<OrderLineDto>();

    public decimal TotalAmount { get; set; }

    public string Currency { get; set; } = "USD";

    public DateTimeOffset PlacedAt { get; set; }
}