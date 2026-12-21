namespace OrderService.Checkout;

public sealed class StockReductionRecord
{
    public Guid ProductId { get; init; }

    public int Quantity { get; init; }
}