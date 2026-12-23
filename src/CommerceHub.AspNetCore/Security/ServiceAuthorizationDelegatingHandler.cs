using Microsoft.Extensions.Options;

namespace CommerceHub.AspNetCore.Security;

/// <summary>Attaches a configured service JWT when no caller authorization header was forwarded.</summary>
public sealed class ServiceAuthorizationDelegatingHandler : DelegatingHandler
{
    private readonly IOptionsMonitor<CommerceHubJwtOptions> _options;

    public ServiceAuthorizationDelegatingHandler(IOptionsMonitor<CommerceHubJwtOptions> options)
    {
        _options = options;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var serviceToken = _options.CurrentValue.ServiceToken;
        if (!request.Headers.Contains("Authorization")
            && !string.IsNullOrWhiteSpace(serviceToken))
        {
            request.Headers.TryAddWithoutValidation("Authorization", $"Bearer {serviceToken}");
        }

        return base.SendAsync(request, cancellationToken);
    }
}