using CommerceHub.Contracts.Common;

namespace CommerceHub.Contracts.Models;

public sealed class Cart
{
    public Guid CartId { get; set; }

    public CustomerInfo Customer { get; set; } = new();

    public IReadOnlyList<CartItem> Items { get; set; } = Array.Empty<CartItem>();

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}