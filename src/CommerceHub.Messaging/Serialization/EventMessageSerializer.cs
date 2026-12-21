using System.Text.Json;
using CommerceHub.Contracts.Events;

namespace CommerceHub.Messaging.Serialization;

public static class EventMessageSerializer
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    public static byte[] Serialize<TEvent>(TEvent integrationEvent, string eventType)
        where TEvent : class
    {
        var envelope = new IntegrationEventEnvelope
        {
            EventType = eventType,
            Payload = JsonSerializer.Serialize(integrationEvent, SerializerOptions),
            MessageId = Guid.NewGuid(),
            CorrelationId = (integrationEvent as IntegrationEvent)?.CorrelationId
                ?? (integrationEvent as IntegrationEvent)?.EventId.ToString(),
            OccurredAt = DateTimeOffset.UtcNow,
        };

        return JsonSerializer.SerializeToUtf8Bytes(envelope, SerializerOptions);
    }

    public static TEvent DeserializePayload<TEvent>(ReadOnlySpan<byte> body)
        where TEvent : class
    {
        var envelope = JsonSerializer.Deserialize<IntegrationEventEnvelope>(body, SerializerOptions)
            ?? throw new InvalidOperationException("Message body is not a valid integration envelope.");

        var payload = JsonSerializer.Deserialize<TEvent>(envelope.Payload, SerializerOptions)
            ?? throw new InvalidOperationException($"Unable to deserialize payload to {typeof(TEvent).Name}.");

        return payload;
    }
}