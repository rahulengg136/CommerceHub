using CommerceHub.Contracts.Common;

namespace CommerceHub.Contracts.DTOs.Cart;

public sealed class CartResponse
{
    public Guid CartId { get; set; }

    public CustomerInfo Customer { get; set; } = new();

    public IReadOnlyList<CartItemResponse> Items { get; set; } = Array.Empty<CartItemResponse>();

    public DateTimeOffset UpdatedAt { get; set; }
}