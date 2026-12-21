namespace OrderService.Infrastructure.Clients;

public sealed class CartSnapshot
{
    public Guid CustomerId { get; set; }

    public IReadOnlyList<CartLineSnapshot> Items { get; set; } = Array.Empty<CartLineSnapshot>();

    public decimal Subtotal { get; set; }

    public string Currency { get; set; } = "USD";
}

public sealed class CartLineSnapshot
{
    public Guid ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineSubtotal { get; set; }

    public string Currency { get; set; } = "USD";
}