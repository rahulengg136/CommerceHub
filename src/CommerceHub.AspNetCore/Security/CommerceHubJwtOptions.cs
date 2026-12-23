namespace CommerceHub.AspNetCore.Security;

public sealed class CommerceHubJwtOptions
{
    public const string SectionName = "Authentication:Jwt";

    public string Issuer { get; set; } = "CommerceHub";

    public string Audience { get; set; } = "CommerceHub.Api";

    /// <summary>Symmetric signing key (minimum 32 characters for HS256).</summary>
    public string SigningKey { get; set; } = "";

    public int ExpiryMinutes { get; set; } = 60;

    /// <summary>Optional pre-built bearer token for the Service role (inter-service calls).</summary>
    public string? ServiceToken { get; set; }
}