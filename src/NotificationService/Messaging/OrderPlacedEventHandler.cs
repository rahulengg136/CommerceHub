using CommerceHub.Contracts.Events;
using CommerceHub.Messaging.Abstractions;

namespace NotificationService.Messaging;

public sealed class OrderPlacedEventHandler : IEventHandler<OrderPlacedEvent>
{
    private readonly ILogger<OrderPlacedEventHandler> _logger;

    public OrderPlacedEventHandler(ILogger<OrderPlacedEventHandler> logger)
    {
        _logger = logger;
    }

    public Task HandleAsync(OrderPlacedEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation(
            """
            NOTIFICATION — Order placed
            OrderId: {OrderId}
            CustomerId: {CustomerId}
            Total: {Total} {Currency}
            Items: {ItemCount}
            """,
            integrationEvent.OrderId,
            integrationEvent.Customer.CustomerId,
            integrationEvent.TotalAmount,
            integrationEvent.Currency,
            integrationEvent.Items.Count);

        return Task.CompletedTask;
    }
}