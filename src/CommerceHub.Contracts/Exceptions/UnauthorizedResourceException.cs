namespace CommerceHub.Contracts.Exceptions;

public sealed class UnauthorizedResourceException : CommerceHubException
{
    public UnauthorizedResourceException(string message = "You are not authorized to access this resource.")
        : base(401, "Unauthorized", message)
    {
    }
}