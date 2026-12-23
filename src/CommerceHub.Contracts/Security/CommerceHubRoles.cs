namespace CommerceHub.Contracts.Security;

public static class CommerceHubRoles
{
    public const string Admin = "Admin";

    public const string Customer = "Customer";

  /// <summary>Machine identity for trusted inter-service calls (e.g. checkout inventory updates).</summary>
    public const string Service = "Service";
}