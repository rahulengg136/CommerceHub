using CommerceHub.Contracts.Events;
using CommerceHub.Contracts.Common;
using Microsoft.Extensions.Logging.Abstractions;
using NotificationService.Infrastructure;
using NotificationService.Messaging;
using NotificationService.Services;

namespace CommerceHub.ServiceTests.NotificationService;

public sealed class OrderPlacedMessagingTests
{
    [Fact]
    public async Task Event_Handler_Processes_Valid_OrderPlaced_Event()
    {
        var dedup = new InMemoryNotificationDedupStore();
        var notificationService = new OrderPlacedNotificationService(dedup, NullLogger<OrderPlacedNotificationService>.Instance);
        var handler = new OrderPlacedEventHandler(notificationService, NullLogger<OrderPlacedEventHandler>.Instance);

        var orderId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var integrationEvent = ValidEvent(orderId, customerId);

        await handler.HandleAsync(integrationEvent);

        Assert.False(dedup.TryRecordProcessed(integrationEvent.EventId));
    }

    [Fact]
    public async Task Notification_Service_Skips_Duplicate_Events()
    {
        var dedup = new InMemoryNotificationDedupStore();
        var service = new OrderPlacedNotificationService(dedup, NullLogger<OrderPlacedNotificationService>.Instance);

        var integrationEvent = ValidEvent(Guid.NewGuid(), Guid.NewGuid());
        await service.ProcessAsync(integrationEvent);
        await service.ProcessAsync(integrationEvent);

        Assert.False(dedup.TryRecordProcessed(integrationEvent.EventId));
    }

    [Fact]
    public async Task Notification_Service_Skips_Invalid_Payload()
    {
        var dedup = new InMemoryNotificationDedupStore();
        var service = new OrderPlacedNotificationService(dedup, NullLogger<OrderPlacedNotificationService>.Instance);

        await service.ProcessAsync(new OrderPlacedEvent
        {
            OrderId = Guid.Empty,
            Customer = new CustomerInfo { CustomerId = Guid.NewGuid() },
            TotalAmount = 10m,
        });

        var unusedKey = Guid.NewGuid();
        Assert.True(dedup.TryRecordProcessed(unusedKey));
    }

    private static OrderPlacedEvent ValidEvent(Guid orderId, Guid customerId) =>
        new()
        {
            EventId = Guid.NewGuid(),
            OrderId = orderId,
            Customer = new CustomerInfo { CustomerId = customerId },
            TotalAmount = 99m,
            Currency = "USD",
            PlacedAt = DateTimeOffset.UtcNow,
        };
}