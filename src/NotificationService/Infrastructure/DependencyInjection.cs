using CommerceHub.Contracts.Events;
using CommerceHub.Messaging;
using static CommerceHub.Messaging.EventBusConstants;
using NotificationService.Configuration;
using NotificationService.Messaging;

namespace NotificationService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddCommerceHubRabbitMq(configuration);

        services.AddRabbitMqEventConsumer<OrderPlacedEvent, OrderPlacedEventHandler, OrderPlacedConsumerOptions>(
            configure: options =>
            {
                options.QueueName = Queues.NotificationOrderPlaced;
                options.RoutingKey = EventTypes.OrderPlaced;
                options.RetryQueueName = Queues.NotificationOrderPlacedRetry;
                options.DeadLetterQueueName = Queues.NotificationOrderPlacedDeadLetter;
                options.DeadLetterRoutingKey = DeadLetterRoutingKeys.NotificationOrderPlaced;
            });

        return services;
    }
}