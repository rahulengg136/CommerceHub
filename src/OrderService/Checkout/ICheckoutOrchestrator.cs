namespace OrderService.Checkout;

public interface ICheckoutOrchestrator
{
    Task<CheckoutResult> CheckoutAsync(Guid customerId, CancellationToken cancellationToken = default);
}