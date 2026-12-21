using System.Text.Json;
using CommerceHub.Messaging.Abstractions;
using Microsoft.Extensions.Logging;

namespace CommerceHub.Messaging.Publishing;

/// <summary>
/// Fallback publisher used when RabbitMQ is disabled.
/// </summary>
public sealed class LoggingEventPublisher : IEventPublisher
{
    private readonly ILogger<LoggingEventPublisher> _logger;

    public LoggingEventPublisher(ILogger<LoggingEventPublisher> logger)
    {
        _logger = logger;
    }

    public Task PublishAsync<TEvent>(TEvent integrationEvent, string routingKey, CancellationToken cancellationToken = default)
        where TEvent : class
    {
        _logger.LogInformation(
            "RabbitMQ disabled — event {EventType} with routing key {RoutingKey}: {Payload}",
            typeof(TEvent).Name,
            routingKey,
            JsonSerializer.Serialize(integrationEvent));
        return Task.CompletedTask;
    }
}