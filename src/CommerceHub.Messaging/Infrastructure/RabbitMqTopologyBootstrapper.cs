using CommerceHub.Messaging.Configuration;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace CommerceHub.Messaging.Infrastructure;

public sealed class RabbitMqTopologyBootstrapper
{
    private readonly RabbitMqOptions _options;

    public RabbitMqTopologyBootstrapper(IOptions<RabbitMqOptions> options)
    {
        _options = options.Value;
    }

    public async Task EnsurePublisherTopologyAsync(IChannel channel, CancellationToken cancellationToken = default)
    {
        await channel.ExchangeDeclareAsync(
            _options.EventsExchange,
            ExchangeType.Topic,
            durable: true,
            cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            _options.DeadLetterExchange,
            ExchangeType.Topic,
            durable: true,
            cancellationToken: cancellationToken);
    }

    public async Task EnsureConsumerTopologyAsync(
        IChannel channel,
        EventConsumerOptions consumerOptions,
        CancellationToken cancellationToken = default)
    {
        await EnsurePublisherTopologyAsync(channel, cancellationToken);

        var mainArgs = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = _options.DeadLetterExchange,
            ["x-dead-letter-routing-key"] = consumerOptions.DeadLetterRoutingKey,
        };

        await channel.QueueDeclareAsync(
            consumerOptions.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: mainArgs,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            consumerOptions.QueueName,
            _options.EventsExchange,
            consumerOptions.RoutingKey,
            cancellationToken: cancellationToken);

        var retryArgs = new Dictionary<string, object?>
        {
            ["x-message-ttl"] = _options.RetryDelayMilliseconds,
            ["x-dead-letter-exchange"] = _options.EventsExchange,
            ["x-dead-letter-routing-key"] = consumerOptions.RoutingKey,
        };

        await channel.QueueDeclareAsync(
            consumerOptions.RetryQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: retryArgs,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            consumerOptions.DeadLetterQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            consumerOptions.DeadLetterQueueName,
            _options.DeadLetterExchange,
            consumerOptions.DeadLetterRoutingKey,
            cancellationToken: cancellationToken);
    }
}