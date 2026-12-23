using CommerceHub.Contracts.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CommerceHub.AspNetCore.Errors;

public sealed class CommerceHubGlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<CommerceHubGlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public CommerceHubGlobalExceptionHandler(
        ILogger<CommerceHubGlobalExceptionHandler> logger,
        IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail, extensions) = MapException(exception);

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(exception, "Unhandled server error on {Method} {Path}", httpContext.Request.Method, httpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning(exception, "Handled client error ({StatusCode}) on {Method} {Path}", statusCode, httpContext.Request.Method, httpContext.Request.Path);
        }

        if (_environment.IsDevelopment() && statusCode >= StatusCodes.Status500InternalServerError)
        {
            extensions = new Dictionary<string, object?>(extensions ?? new Dictionary<string, object?>())
            {
                ["developerMessage"] = exception.Message,
            };
        }

        var problem = CommerceHubProblemDetailsFactory.Create(httpContext, statusCode, title, detail, extensions);
        await CommerceHubProblemDetailsFactory.WriteAsync(httpContext, problem, cancellationToken);
        return true;
    }

    private static (int StatusCode, string Title, string Detail, IReadOnlyDictionary<string, object?>? Extensions) MapException(
        Exception exception)
    {
        return exception switch
        {
            CommerceHubException hub => (
                hub.StatusCode,
                hub.Title,
                hub.Message,
                hub switch
                {
                    DownstreamServiceException downstream => new Dictionary<string, object?>
                    {
                        ["downstreamService"] = downstream.ServiceName,
                    },
                    _ => null,
                }),
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                "You are not authorized to perform this action.",
                null),
            KeyNotFoundException => (
                StatusCodes.Status404NotFound,
                "Not Found",
                "The requested resource was not found.",
                null),
            _ => (
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "An unexpected error occurred. Please try again later or contact support with the trace identifier.",
                null),
        };
    }
}