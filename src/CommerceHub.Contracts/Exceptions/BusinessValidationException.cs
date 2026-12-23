namespace CommerceHub.Contracts.Exceptions;

public sealed class BusinessValidationException : CommerceHubException
{
    public BusinessValidationException(string message)
        : base(400, "Bad Request", message)
    {
    }
}