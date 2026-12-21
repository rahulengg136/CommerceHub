namespace CommerceHub.Contracts.Models;

public sealed class OrderItem
{
    public Guid OrderItemId { get; set; }

    public Guid ProductId { get; set; }

    public Guid? VariantId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public string? Size { get; set; }

    public string? Design { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal { get; set; }

    public string Currency { get; set; } = "USD";
}