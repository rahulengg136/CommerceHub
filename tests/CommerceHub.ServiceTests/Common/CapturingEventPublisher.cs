using CommerceHub.Messaging.Abstractions;

namespace CommerceHub.ServiceTests.Common;

internal sealed class CapturingEventPublisher : IEventPublisher
{
    public List<(object Event, string RoutingKey)> Published { get; } = [];

    public Task PublishAsync<TEvent>(TEvent integrationEvent, string routingKey, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        Published.Add((integrationEvent, routingKey));
        return Task.CompletedTask;
    }
}