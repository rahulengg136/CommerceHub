namespace CommerceHub.Messaging.Serialization;

public sealed class IntegrationEventEnvelope
{
    public string EventType { get; set; } = string.Empty;

    public string Payload { get; set; } = string.Empty;

    public Guid MessageId { get; set; }

    public string? CorrelationId { get; set; }

    public DateTimeOffset OccurredAt { get; set; }
}