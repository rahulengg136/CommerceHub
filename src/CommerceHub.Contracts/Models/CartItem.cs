namespace CommerceHub.Contracts.Models;

public sealed class CartItem
{
    public Guid CartItemId { get; set; }

    public Guid ProductId { get; set; }

    public Guid? VariantId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public string Currency { get; set; } = "USD";

    public DateTimeOffset AddedAt { get; set; }

    public DateTimeOffset? UpdatedAt { get; set; }
}