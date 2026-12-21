namespace CommerceHub.Messaging.Serialization;

public sealed class InvalidIntegrationMessageException : Exception
{
    public InvalidIntegrationMessageException(string message)
        : base(message)
    {
    }
}