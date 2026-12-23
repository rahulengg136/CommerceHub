using CommerceHub.Contracts.ServiceDiscovery;

namespace CommerceHub.Messaging.Configuration;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMQ";

    public bool Enabled { get; set; } = true;

    public string Host { get; set; } = DockerComposeServiceDiscovery.RabbitMq;

    public int Port { get; set; } = 5672;

    public string UserName { get; set; } = "guest";

    public string Password { get; set; } = "guest";

    public string EventsExchange { get; set; } = "commercehub.events";

    public string DeadLetterExchange { get; set; } = "commercehub.events.dlx";

    public int RetryDelayMilliseconds { get; set; } = 5000;

    public int MaxRetryAttempts { get; set; } = 3;

    public ushort PrefetchCount { get; set; } = 10;
}