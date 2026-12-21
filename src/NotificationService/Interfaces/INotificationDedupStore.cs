namespace NotificationService.Interfaces;

public interface INotificationDedupStore
{
    /// <summary>
    /// Returns true when the idempotency key is recorded for the first time.
    /// </summary>
    bool TryRecordProcessed(Guid idempotencyKey);
}