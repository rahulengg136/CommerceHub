namespace CommerceHub.Messaging;

public static class EventBusConstants
{
    public const string RetryCountHeader = "x-commercehub-retry-count";

    public static class Queues
    {
        public const string NotificationOrderPlaced = "notification.order-placed";
        public const string NotificationOrderPlacedRetry = "notification.order-placed.retry";
        public const string NotificationOrderPlacedDeadLetter = "notification.order-placed.dlq";
    }

    public static class DeadLetterRoutingKeys
    {
        public const string NotificationOrderPlaced = "notification.order-placed.dlq";
    }
}