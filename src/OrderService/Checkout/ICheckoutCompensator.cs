namespace OrderService.Checkout;

/// <summary>
/// Compensating actions for failed checkout (inventory rollback today; extensible for saga).
/// </summary>
public interface ICheckoutCompensator
{
    Task CompensateAsync(CheckoutContext context, CancellationToken cancellationToken = default);
}