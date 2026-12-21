namespace CommerceHub.Contracts.Common;

/// <summary>
/// Customer identity carried across HTTP and messaging integrations.
/// </summary>
public sealed class CustomerInfo
{
    public Guid CustomerId { get; set; }

    public string? Email { get; set; }

    public string? DisplayName { get; set; }
}