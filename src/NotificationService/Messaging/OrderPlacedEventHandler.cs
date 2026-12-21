using CommerceHub.Contracts.Events;
using CommerceHub.Messaging.Abstractions;
using NotificationService.Interfaces;

namespace NotificationService.Messaging;

/// <summary>
/// RabbitMQ adapter: delegates to notification business service (keeps messaging separate from domain logic).
/// </summary>
public sealed class OrderPlacedEventHandler : IEventHandler<OrderPlacedEvent>
{
    private readonly IOrderPlacedNotificationService _notificationService;
    private readonly ILogger<OrderPlacedEventHandler> _logger;

    public OrderPlacedEventHandler(
        IOrderPlacedNotificationService notificationService,
        ILogger<OrderPlacedEventHandler> logger)
    {
        _notificationService = notificationService;
        _logger = logger;
    }

    public async Task HandleAsync(OrderPlacedEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        try
        {
            await _notificationService.ProcessAsync(integrationEvent, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "OrderPlaced notification processing failed for OrderId {OrderId}",
                integrationEvent.OrderId);
            throw;
        }
    }
}