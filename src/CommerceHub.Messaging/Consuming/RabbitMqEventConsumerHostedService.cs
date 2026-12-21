using System.Text;
using CommerceHub.Messaging.Abstractions;
using static CommerceHub.Messaging.EventBusConstants;
using CommerceHub.Messaging.Configuration;
using CommerceHub.Messaging.Infrastructure;
using CommerceHub.Messaging.Serialization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace CommerceHub.Messaging.Consuming;

public sealed class RabbitMqEventConsumerHostedService<TEvent, TOptions> : BackgroundService
    where TEvent : class
    where TOptions : EventConsumerOptions, new()
{
    private readonly RabbitMqOptions _rabbitOptions;
    private readonly TOptions _consumerOptions;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqConnectionManager _connectionManager;
    private readonly RabbitMqTopologyBootstrapper _topologyBootstrapper;
    private readonly ILogger<RabbitMqEventConsumerHostedService<TEvent, TOptions>> _logger;

    public RabbitMqEventConsumerHostedService(
        IOptions<RabbitMqOptions> rabbitOptions,
        IOptions<TOptions> consumerOptions,
        IServiceScopeFactory scopeFactory,
        RabbitMqConnectionManager connectionManager,
        RabbitMqTopologyBootstrapper topologyBootstrapper,
        ILogger<RabbitMqEventConsumerHostedService<TEvent, TOptions>> logger)
    {
        _rabbitOptions = rabbitOptions.Value;
        _consumerOptions = consumerOptions.Value;
        _scopeFactory = scopeFactory;
        _connectionManager = connectionManager;
        _topologyBootstrapper = topologyBootstrapper;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_rabbitOptions.Enabled)
        {
            _logger.LogWarning(
                "RabbitMQ consumer for {Queue} is disabled.",
                _consumerOptions.QueueName);
            return;
        }

        await using var channel = await _connectionManager.CreateChannelAsync(stoppingToken);
        await _topologyBootstrapper.EnsureConsumerTopologyAsync(channel, _consumerOptions, stoppingToken);
        await channel.BasicQosAsync(0, _rabbitOptions.PrefetchCount, false, stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += async (_, deliverEvent) =>
        {
            await HandleDeliveryAsync(channel, deliverEvent, stoppingToken);
        };

        await channel.BasicConsumeAsync(
            _consumerOptions.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation(
            "Listening on queue {Queue} for routing key {RoutingKey}",
            _consumerOptions.QueueName,
            _consumerOptions.RoutingKey);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }

    private async Task HandleDeliveryAsync(IChannel channel, BasicDeliverEventArgs deliverEvent, CancellationToken cancellationToken)
    {
        var deliveryTag = deliverEvent.DeliveryTag;
        try
        {
            if (!EventMessageSerializer.TryDeserializePayload<TEvent>(
                    deliverEvent.Body.Span,
                    out var integrationEvent,
                    out var deserializeError) ||
                integrationEvent is null)
            {
                _logger.LogWarning(
                    "Invalid message on queue {Queue}. Acking without retry. Reason: {Reason}",
                    _consumerOptions.QueueName,
                    deserializeError);
                await channel.BasicAckAsync(deliveryTag, multiple: false, cancellationToken);
                return;
            }

            await using var scope = _scopeFactory.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredService<IEventHandler<TEvent>>();
            await handler.HandleAsync(integrationEvent, cancellationToken);

            await channel.BasicAckAsync(deliveryTag, multiple: false, cancellationToken);
        }
        catch (InvalidIntegrationMessageException ex)
        {
            _logger.LogWarning(ex, "Invalid integration message on queue {Queue}. Acking without retry.", _consumerOptions.QueueName);
            await channel.BasicAckAsync(deliveryTag, multiple: false, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling message on queue {Queue}", _consumerOptions.QueueName);
            await HandleFailureAsync(channel, deliverEvent, cancellationToken);
        }
    }

    private async Task HandleFailureAsync(IChannel channel, BasicDeliverEventArgs deliverEvent, CancellationToken cancellationToken)
    {
        var retryCount = GetRetryCount(deliverEvent.BasicProperties);
        if (retryCount < _rabbitOptions.MaxRetryAttempts)
        {
            var properties = new BasicProperties
            {
                ContentType = deliverEvent.BasicProperties.ContentType,
                DeliveryMode = DeliveryModes.Persistent,
                Headers = new Dictionary<string, object?>(deliverEvent.BasicProperties.Headers ?? new Dictionary<string, object?>())
                {
                    [RetryCountHeader] = retryCount + 1,
                },
            };

            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: _consumerOptions.RetryQueueName,
                mandatory: false,
                basicProperties: properties,
                body: deliverEvent.Body,
                cancellationToken: cancellationToken);

            await channel.BasicAckAsync(deliverEvent.DeliveryTag, multiple: false, cancellationToken);
            return;
        }

        var deadLetterProperties = new BasicProperties
        {
            ContentType = deliverEvent.BasicProperties.ContentType,
            DeliveryMode = DeliveryModes.Persistent,
            Headers = deliverEvent.BasicProperties.Headers is null
                ? null
                : new Dictionary<string, object?>(deliverEvent.BasicProperties.Headers),
        };

        await channel.BasicPublishAsync(
            exchange: _rabbitOptions.DeadLetterExchange,
            routingKey: _consumerOptions.DeadLetterRoutingKey,
            mandatory: false,
            basicProperties: deadLetterProperties,
            body: deliverEvent.Body,
            cancellationToken: cancellationToken);

        await channel.BasicAckAsync(deliverEvent.DeliveryTag, multiple: false, cancellationToken);
        _logger.LogWarning(
            "Message sent to dead-letter routing key {DeadLetterRoutingKey} after {RetryCount} retries",
            _consumerOptions.DeadLetterRoutingKey,
            retryCount);
    }

    private static int GetRetryCount(IReadOnlyBasicProperties properties)
    {
        if (properties.Headers is null ||
            !properties.Headers.TryGetValue(RetryCountHeader, out var value) ||
            value is null)
        {
            return 0;
        }

        return value switch
        {
            byte b => b,
            int i => i,
            long l => (int)l,
            ReadOnlyMemory<byte> rom => int.TryParse(Encoding.UTF8.GetString(rom.Span), out var parsed) ? parsed : 0,
            byte[] bytes => int.TryParse(Encoding.UTF8.GetString(bytes), out var parsed) ? parsed : 0,
            _ => 0,
        };
    }
}