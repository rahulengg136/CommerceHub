namespace CommerceHub.Contracts.DTOs.Cart;

public sealed class CartItemResponse
{
    public Guid CartItemId { get; set; }

    public Guid ProductId { get; set; }

    public Guid? VariantId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public string Currency { get; set; } = "USD";
}