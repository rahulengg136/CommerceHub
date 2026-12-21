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
        if (!TryDeserializePayload<TEvent>(body, out var payload, out var error))
        {
            throw new InvalidIntegrationMessageException(error ?? "Invalid integration message.");
        }

        return payload!;
    }

    public static bool TryDeserializePayload<TEvent>(
        ReadOnlySpan<byte> body,
        out TEvent? payload,
        out string? error)
        where TEvent : class
    {
        payload = null;
        error = null;

        try
        {
            var envelope = JsonSerializer.Deserialize<IntegrationEventEnvelope>(body, SerializerOptions);
            if (envelope is null || string.IsNullOrWhiteSpace(envelope.Payload))
            {
                error = "Message body is not a valid integration envelope.";
                return false;
            }

            payload = JsonSerializer.Deserialize<TEvent>(envelope.Payload, SerializerOptions);
            if (payload is null)
            {
                error = $"Unable to deserialize payload to {typeof(TEvent).Name}.";
                return false;
            }

            return true;
        }
        catch (JsonException ex)
        {
            error = $"JSON parse error: {ex.Message}";
            return false;
        }
    }
}