using OrderService.Interfaces;

namespace OrderService.Checkout;

public sealed class CheckoutCompensator : ICheckoutCompensator
{
    private readonly IInventoryServiceClient _inventoryClient;
    private readonly ILogger<CheckoutCompensator> _logger;

    public CheckoutCompensator(IInventoryServiceClient inventoryClient, ILogger<CheckoutCompensator> logger)
    {
        _inventoryClient = inventoryClient;
        _logger = logger;
    }

    public async Task CompensateAsync(CheckoutContext context, CancellationToken cancellationToken = default)
    {
        if (context.CompletedReductions.Count == 0)
        {
            return;
        }

        _logger.LogWarning(
            "Compensating checkout for customer {CustomerId} at phase {Phase}",
            context.CustomerId,
            context.Phase);

        foreach (var reduction in context.CompletedReductions)
        {
            await _inventoryClient.RestoreStockAsync(reduction.ProductId, reduction.Quantity, cancellationToken);
        }

        context.Phase = CheckoutPhase.Failed;
    }
}