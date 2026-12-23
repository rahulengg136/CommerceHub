namespace CommerceHub.Contracts.Exceptions;

public sealed class DownstreamServiceException : CommerceHubException
{
    public DownstreamServiceException(string serviceName, string message, Exception? innerException = null)
        : base(502, "Bad Gateway", message, innerException)
    {
        ServiceName = serviceName;
    }

    public string ServiceName { get; }
}