using Microsoft.AspNetCore.Mvc;
using Yarp.ReverseProxy.Forwarder;

namespace ApiGateway.Middleware;

/// <summary>
/// Converts YARP forwarder failures into consistent problem+json responses when the downstream call fails.
/// </summary>
public sealed class ForwarderErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ForwarderErrorHandlingMiddleware> _logger;

    public ForwarderErrorHandlingMiddleware(
        RequestDelegate next,
        ILogger<ForwarderErrorHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        await _next(context);

        var errorFeature = context.GetForwarderErrorFeature();
        if (errorFeature?.Error is not ForwarderError forwarderError)
        {
            return;
        }

        var exception = errorFeature.Exception;
        if (exception is not null)
        {
            _logger.LogError(
                exception,
                "Reverse proxy failed for {Method} {Path} ({ForwarderError})",
                context.Request.Method,
                context.Request.Path,
                forwarderError);
        }
        else
        {
            _logger.LogWarning(
                "Reverse proxy failed for {Method} {Path} ({ForwarderError})",
                context.Request.Method,
                context.Request.Path,
                forwarderError);
        }

        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.ContentType = "application/problem+json";

        if (forwarderError == ForwarderError.RequestCanceled)
        {
            return;
        }

        var statusCode = forwarderError switch
        {
            ForwarderError.RequestTimedOut => StatusCodes.Status504GatewayTimeout,
            ForwarderError.NoAvailableDestinations => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status502BadGateway,
        };

        context.Response.StatusCode = statusCode;

        var title = statusCode switch
        {
            StatusCodes.Status504GatewayTimeout => "Gateway Timeout",
            StatusCodes.Status503ServiceUnavailable => "Service Unavailable",
            _ => "Bad Gateway",
        };

        var problem = new ProblemDetails
        {
            Title = title,
            Status = statusCode,
            Detail = "The request could not be completed by an upstream microservice. Ensure all backing services are running.",
            Instance = context.Request.Path.Value,
        };
        problem.Extensions["traceId"] = context.TraceIdentifier;
        problem.Extensions["forwarderError"] = forwarderError.ToString();

        await context.Response.WriteAsJsonAsync(problem);
    }
}