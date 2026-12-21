namespace OrderService.Checkout;

/// <summary>
/// Ordered phases for checkout; supports future saga state persistence and resume.
/// </summary>
public enum CheckoutPhase
{
    NotStarted = 0,
    CartLoaded = 1,
    StockValidated = 2,
    StockReduced = 3,
    OrderPersisted = 4,
    CartCleared = 5,
    EventPublished = 6,
    Completed = 7,
    Failed = 8,
}