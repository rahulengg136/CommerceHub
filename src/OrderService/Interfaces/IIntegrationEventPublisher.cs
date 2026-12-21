using CommerceHub.Contracts.Events;

namespace OrderService.Interfaces;

public interface IIntegrationEventPublisher
{
    Task PublishOrderPlacedAsync(OrderPlacedEvent orderPlaced, CancellationToken cancellationToken = default);
}