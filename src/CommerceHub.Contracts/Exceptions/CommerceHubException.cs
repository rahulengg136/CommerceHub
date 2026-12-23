namespace CommerceHub.Contracts.Exceptions;

public abstract class CommerceHubException : Exception
{
    protected CommerceHubException(int statusCode, string title, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        StatusCode = statusCode;
        Title = title;
    }

    public int StatusCode { get; }

    public string Title { get; }
}