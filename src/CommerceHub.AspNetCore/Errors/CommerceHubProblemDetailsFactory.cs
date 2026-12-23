using Microsoft.AspNetCore.Mvc;

namespace CommerceHub.AspNetCore.Errors;

public static class CommerceHubProblemDetailsFactory
{
    public const string TraceIdKey = "traceId";

    public static ProblemDetails Create(
        HttpContext httpContext,
        int statusCode,
        string title,
        string detail,
        IReadOnlyDictionary<string, object?>? extensions = null)
    {
        var problem = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path.Value,
            Type = $"https://httpstatuses.com/{statusCode}",
        };

        problem.Extensions[TraceIdKey] = httpContext.TraceIdentifier;

        if (extensions is null)
        {
            return problem;
        }

        foreach (var (key, value) in extensions)
        {
            problem.Extensions[key] = value;
        }

        return problem;
    }

    public static ValidationProblemDetails CreateValidation(
        HttpContext httpContext,
        IDictionary<string, string[]> errors)
    {
        var problem = new ValidationProblemDetails(errors)
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "Validation Failed",
            Detail = "One or more validation errors occurred.",
            Instance = httpContext.Request.Path.Value,
            Type = "https://httpstatuses.com/400",
        };

        problem.Extensions[TraceIdKey] = httpContext.TraceIdentifier;
        return problem;
    }

    public static async Task WriteAsync(
        HttpContext httpContext,
        ProblemDetails problem,
        CancellationToken cancellationToken = default)
    {
        if (httpContext.Response.HasStarted)
        {
            return;
        }

        httpContext.Response.Clear();
        httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(problem, cancellationToken);
    }
}