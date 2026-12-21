using CommerceHub.Contracts.Events;
using NotificationService.Interfaces;

namespace NotificationService.Services;

public sealed class OrderPlacedNotificationService : IOrderPlacedNotificationService
{
    private readonly INotificationDedupStore _dedupStore;
    private readonly ILogger<OrderPlacedNotificationService> _logger;

    public OrderPlacedNotificationService(
        INotificationDedupStore dedupStore,
        ILogger<OrderPlacedNotificationService> logger)
    {
        _dedupStore = dedupStore;
        _logger = logger;
    }

    public Task ProcessAsync(OrderPlacedEvent orderPlaced, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!TryValidate(orderPlaced, out var validationError))
        {
            _logger.LogWarning(
                "Skipping invalid OrderPlacedEvent. OrderId: {OrderId}, Reason: {Reason}",
                orderPlaced.OrderId,
                validationError);
            return Task.CompletedTask;
        }

        var idempotencyKey = orderPlaced.EventId != Guid.Empty ? orderPlaced.EventId : orderPlaced.OrderId;
        if (!_dedupStore.TryRecordProcessed(idempotencyKey))
        {
            _logger.LogInformation(
                "Duplicate OrderPlacedEvent skipped. EventId: {EventId}, OrderId: {OrderId}",
                orderPlaced.EventId,
                orderPlaced.OrderId);
            return Task.CompletedTask;
        }

        var notificationTimestamp = DateTimeOffset.UtcNow;
        _logger.LogInformation(
            "Order placed notification generated. CustomerId: {CustomerId}, OrderId: {OrderId}, OrderTotal: {OrderTotal}, NotificationTimestamp: {NotificationTimestamp}",
            orderPlaced.Customer.CustomerId,
            orderPlaced.OrderId,
            orderPlaced.TotalAmount,
            notificationTimestamp);

        return Task.CompletedTask;
    }

    private static bool TryValidate(OrderPlacedEvent orderPlaced, out string? error)
    {
        if (orderPlaced.OrderId == Guid.Empty)
        {
            error = "OrderId is required.";
            return false;
        }

        if (orderPlaced.Customer.CustomerId == Guid.Empty)
        {
            error = "CustomerId is required.";
            return false;
        }

        if (orderPlaced.TotalAmount < 0)
        {
            error = "OrderTotal cannot be negative.";
            return false;
        }

        error = null;
        return true;
    }
}