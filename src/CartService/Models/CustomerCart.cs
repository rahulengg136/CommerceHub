using System.Collections.Concurrent;

namespace CartService.Models;

public sealed class CustomerCart
{
    public Guid CustomerId { get; init; }

    public ConcurrentDictionary<Guid, CartItem> Items { get; } = new();

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}