namespace OrderService.Infrastructure.Clients;

internal sealed class CartRemoteDto
{
    public Guid CustomerId { get; set; }

    public List<CartLineRemoteDto>? Items { get; set; }

    public decimal Subtotal { get; set; }

    public string Currency { get; set; } = "USD";
}

internal sealed class CartLineRemoteDto
{
    public Guid ProductId { get; set; }

    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineSubtotal { get; set; }

    public string Currency { get; set; } = "USD";
}