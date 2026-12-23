namespace CommerceHub.Contracts.ServiceDiscovery;

public static class ServiceEndpointValidation
{
    public static bool IsValidHttpBaseUrl(string? value) =>
        !string.IsNullOrWhiteSpace(value)
        && Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}