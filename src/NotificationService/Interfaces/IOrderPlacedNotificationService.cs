using CommerceHub.Contracts.Events;

namespace NotificationService.Interfaces;

public interface IOrderPlacedNotificationService
{
    Task ProcessAsync(OrderPlacedEvent orderPlaced, CancellationToken cancellationToken = default);
}