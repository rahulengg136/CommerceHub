using CommerceHub.Contracts.Events;
using CommerceHub.Contracts.Common;
using CommerceHub.ServiceTests.Common;
using OrderService.Infrastructure.Messaging;

namespace CommerceHub.ServiceTests.OrderService;

public sealed class OrderIntegrationEventPublisherTests
{
    [Fact]
    public async Task PublishOrderPlaced_Uses_OrderPlaced_Routing_Key()
    {
        var capture = new CapturingEventPublisher();
        var publisher = new OrderIntegrationEventPublisher(capture);

        var integrationEvent = new OrderPlacedEvent
        {
            OrderId = Guid.NewGuid(),
            Customer = new CustomerInfo { CustomerId = Guid.NewGuid() },
            TotalAmount = 42.50m,
            Currency = "USD",
        };

        await publisher.PublishOrderPlacedAsync(integrationEvent);

        Assert.Single(capture.Published);
        Assert.Equal(EventTypes.OrderPlaced, capture.Published[0].RoutingKey);
        Assert.Same(integrationEvent, capture.Published[0].Event);
    }
}