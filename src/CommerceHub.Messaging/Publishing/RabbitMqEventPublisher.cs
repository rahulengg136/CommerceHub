using CommerceHub.Contracts.Events;
using CommerceHub.Messaging.Abstractions;
using CommerceHub.Messaging.Configuration;
using CommerceHub.Messaging.Infrastructure;
using CommerceHub.Messaging.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace CommerceHub.Messaging.Publishing;

public sealed class RabbitMqEventPublisher : IEventPublisher
{
    private readonly RabbitMqOptions _options;
    private readonly RabbitMqConnectionManager _connectionManager;
    private readonly RabbitMqTopologyBootstrapper _topologyBootstrapper;
    private readonly ILogger<RabbitMqEventPublisher> _logger;

    public RabbitMqEventPublisher(
        IOptions<RabbitMqOptions> options,
        RabbitMqConnectionManager connectionManager,
        RabbitMqTopologyBootstrapper topologyBootstrapper,
        ILogger<RabbitMqEventPublisher> logger)
    {
        _options = options.Value;
        _connectionManager = connectionManager;
        _topologyBootstrapper = topologyBootstrapper;
        _logger = logger;
    }

    public async Task PublishAsync<TEvent>(
        TEvent integrationEvent,
        string routingKey,
        CancellationToken cancellationToken = default)
        where TEvent : class
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation(
                "RabbitMQ publishing disabled. Skipped routing key {RoutingKey}. Payload type: {EventType}",
                routingKey,
                typeof(TEvent).Name);
            return;
        }

        var eventType = integrationEvent is IntegrationEvent ie && !string.IsNullOrWhiteSpace(ie.EventType)
            ? ie.EventType
            : routingKey;

        await using var channel = await _connectionManager.CreateChannelAsync(cancellationToken);
        await _topologyBootstrapper.EnsurePublisherTopologyAsync(channel, cancellationToken);

        var body = EventMessageSerializer.Serialize(integrationEvent, eventType);
        var properties = new BasicProperties
        {
            ContentType = "application/json",
            DeliveryMode = DeliveryModes.Persistent,
            MessageId = Guid.NewGuid().ToString(),
            CorrelationId = integrationEvent is IntegrationEvent integration
                ? integration.CorrelationId ?? integration.EventId.ToString()
                : null,
        };

        await channel.BasicPublishAsync(
            exchange: _options.EventsExchange,
            routingKey: routingKey,
            mandatory: false,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogInformation("Published event {EventType} to {RoutingKey}", eventType, routingKey);
    }
}