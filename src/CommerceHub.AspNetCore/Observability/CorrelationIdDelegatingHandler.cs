using CommerceHub.Contracts.Observability;

namespace CommerceHub.AspNetCore.Observability;

public sealed class CorrelationIdDelegatingHandler : DelegatingHandler
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CorrelationIdDelegatingHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var correlationId = _httpContextAccessor.HttpContext?.Items[CorrelationIdMiddleware.ItemKey] as string;
        if (!string.IsNullOrWhiteSpace(correlationId)
            && !request.Headers.Contains(CommerceHubObservabilityHeaders.CorrelationId))
        {
            request.Headers.TryAddWithoutValidation(CommerceHubObservabilityHeaders.CorrelationId, correlationId);
        }

        return base.SendAsync(request, cancellationToken);
    }
}