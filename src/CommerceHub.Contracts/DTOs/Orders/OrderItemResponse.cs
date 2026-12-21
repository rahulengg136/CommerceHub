namespace CommerceHub.Contracts.DTOs.Orders;

public sealed class OrderItemResponse
{
    public Guid OrderItemId { get; set; }

    public Guid ProductId { get; set; }

    public Guid? VariantId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }

    public string Currency { get; set; } = "USD";
}