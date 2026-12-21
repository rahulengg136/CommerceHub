using CommerceHub.Contracts.Events;
using CommerceHub.Messaging.Abstractions;
using OrderService.Interfaces;

namespace OrderService.Infrastructure.Messaging;

/// <summary>
/// Application-specific adapter over the shared event publisher.
/// </summary>
public sealed class OrderIntegrationEventPublisher : IIntegrationEventPublisher
{
    private readonly IEventPublisher _eventPublisher;

    public OrderIntegrationEventPublisher(IEventPublisher eventPublisher)
    {
        _eventPublisher = eventPublisher;
    }

    public Task PublishOrderPlacedAsync(OrderPlacedEvent orderPlaced, CancellationToken cancellationToken = default) =>
        _eventPublisher.PublishAsync(orderPlaced, EventTypes.OrderPlaced, cancellationToken);
}