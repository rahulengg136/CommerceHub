namespace CommerceHub.Contracts.Exceptions;

public sealed class ConflictException : CommerceHubException
{
    public ConflictException(string message)
        : base(409, "Conflict", message)
    {
    }
}