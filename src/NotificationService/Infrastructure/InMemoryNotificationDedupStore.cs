using System.Collections.Concurrent;
using NotificationService.Interfaces;

namespace NotificationService.Infrastructure;

public sealed class InMemoryNotificationDedupStore : INotificationDedupStore
{
    private readonly ConcurrentDictionary<Guid, byte> _processedKeys = new();

    public bool TryRecordProcessed(Guid idempotencyKey) =>
        _processedKeys.TryAdd(idempotencyKey, 0);
}