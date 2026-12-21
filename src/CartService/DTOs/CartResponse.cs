namespace CartService.DTOs;

public sealed class CartResponse
{
    public Guid CustomerId { get; set; }

    public IReadOnlyList<CartLineItemDto> Items { get; set; } = Array.Empty<CartLineItemDto>();

    public decimal Subtotal { get; set; }

    public string Currency { get; set; } = "USD";

    public DateTimeOffset UpdatedAt { get; set; }
}