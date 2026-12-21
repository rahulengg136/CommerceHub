namespace CommerceHub.Contracts.Events;

/// <summary>
/// Base envelope for asynchronous integration events published to the message bus.
/// </summary>
public abstract class IntegrationEvent
{
    public Guid EventId { get; set; } = Guid.NewGuid();

    public string EventType { get; set; } = string.Empty;

    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;

    public string? CorrelationId { get; set; }
}