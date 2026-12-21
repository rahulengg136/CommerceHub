using OrderService.Infrastructure.Clients;
using OrderService.Models;

namespace OrderService.Checkout;

/// <summary>
/// Mutable checkout state passed between orchestration steps (saga-ready).
/// </summary>
public sealed class CheckoutContext
{
    public Guid CustomerId { get; init; }

    public CheckoutPhase Phase { get; set; } = CheckoutPhase.NotStarted;

    public CartSnapshot? Cart { get; set; }

    public List<StockReductionRecord> CompletedReductions { get; } = [];

    public Models.Order? Order { get; set; }

    public string? FailureReason { get; set; }
}