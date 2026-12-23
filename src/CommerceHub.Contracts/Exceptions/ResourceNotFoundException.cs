namespace CommerceHub.Contracts.Exceptions;

public sealed class ResourceNotFoundException : CommerceHubException
{
    public ResourceNotFoundException(string message)
        : base(404, "Not Found", message)
    {
    }
}