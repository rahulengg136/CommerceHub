using System.Diagnostics;
using CommerceHub.Contracts.Observability;
using Serilog.Context;

namespace CommerceHub.AspNetCore.Observability;

public sealed class CorrelationIdMiddleware
{
    public const string ItemKey = "CommerceHub.CorrelationId";

    private readonly RequestDelegate _next;

    public CorrelationIdMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context);
        context.Items[ItemKey] = correlationId;
        context.Request.Headers[CommerceHubObservabilityHeaders.CorrelationId] = correlationId;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[CommerceHubObservabilityHeaders.CorrelationId] = correlationId;
            return Task.CompletedTask;
        });

        var activity = Activity.Current;
        if (activity is not null && !activity.Baggage.Any(b => b.Key == CommerceHubObservabilityHeaders.CorrelationId))
        {
            activity.AddBaggage(CommerceHubObservabilityHeaders.CorrelationId, correlationId);
        }

        using (LogContext.PushProperty("CorrelationId", correlationId))
        {
            await _next(context);
        }
    }

    private static string ResolveCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(CommerceHubObservabilityHeaders.CorrelationId, out var incoming)
            && !string.IsNullOrWhiteSpace(incoming))
        {
            return incoming.ToString();
        }

        return context.TraceIdentifier;
    }
}