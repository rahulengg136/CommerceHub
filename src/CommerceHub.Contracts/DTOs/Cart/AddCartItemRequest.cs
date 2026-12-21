namespace CommerceHub.Contracts.DTOs.Cart;

public sealed class AddCartItemRequest
{
    public Guid ProductId { get; set; }

    public Guid? VariantId { get; set; }

    public int Quantity { get; set; }
}