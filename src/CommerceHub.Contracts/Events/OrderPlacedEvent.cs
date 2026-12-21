using CommerceHub.Contracts.Common;
using CommerceHub.Contracts.Models;

namespace CommerceHub.Contracts.Events;

public sealed class OrderPlacedEvent : IntegrationEvent
{
    public Guid OrderId { get; set; }

    public CustomerInfo Customer { get; set; } = new();

    public IReadOnlyList<OrderItem> Items { get; set; } = Array.Empty<OrderItem>();

    public decimal TotalAmount { get; set; }

    public string Currency { get; set; } = "USD";

    public DateTimeOffset PlacedAt { get; set; }
}