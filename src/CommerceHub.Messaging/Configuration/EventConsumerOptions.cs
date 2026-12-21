namespace CommerceHub.Messaging.Configuration;

public class EventConsumerOptions
{
    public string QueueName { get; set; } = string.Empty;

    public string RoutingKey { get; set; } = string.Empty;

    public string RetryQueueName { get; set; } = string.Empty;

    public string DeadLetterQueueName { get; set; } = string.Empty;

    public string DeadLetterRoutingKey { get; set; } = string.Empty;
}