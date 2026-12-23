namespace CommerceHub.Contracts.Security;

public static class CommerceHubAuthorizationPolicies
{
    public const string AdminOnly = "CommerceHub.AdminOnly";

    public const string CatalogReader = "CommerceHub.CatalogReader";

    public const string CustomerOnly = "CommerceHub.CustomerOnly";

    public const string CustomerResource = "CommerceHub.CustomerResource";

    public const string InventoryOperator = "CommerceHub.InventoryOperator";

    public const string AuthenticatedUser = "CommerceHub.AuthenticatedUser";
}