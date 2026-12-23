using CommerceHub.AspNetCore.Errors;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.WebUtilities;

namespace CommerceHub.AspNetCore.Filters;

/// <summary>
/// Normalizes controller error payloads (e.g. <c>{ message: "..." }</c>) into RFC 7807 problem details.
/// </summary>
public sealed class ProblemDetailsResultFilter : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is not ObjectResult objectResult)
        {
            return;
        }

        if (objectResult.Value is ProblemDetails or ValidationProblemDetails)
        {
            EnsureTraceId(context.HttpContext, objectResult.Value);
            objectResult.ContentTypes.Clear();
            objectResult.ContentTypes.Add("application/problem+json");
            return;
        }

        if (objectResult.StatusCode is null or < StatusCodes.Status400BadRequest)
        {
            return;
        }

        var detail = TryGetDetailMessage(objectResult.Value);
        if (string.IsNullOrWhiteSpace(detail))
        {
            return;
        }

        var status = objectResult.StatusCode.Value;
        var title = ReasonPhrases.GetReasonPhrase(status);
        if (string.IsNullOrWhiteSpace(title))
        {
            title = "Error";
        }

        var problem = CommerceHubProblemDetailsFactory.Create(context.HttpContext, status, title, detail);
        objectResult.Value = problem;
        objectResult.DeclaredType = typeof(ProblemDetails);
        objectResult.ContentTypes.Clear();
        objectResult.ContentTypes.Add("application/problem+json");
    }

    public void OnResultExecuted(ResultExecutedContext context)
    {
    }

    private static void EnsureTraceId(HttpContext httpContext, object value)
    {
        if (value is ProblemDetails problem && !problem.Extensions.ContainsKey(CommerceHubProblemDetailsFactory.TraceIdKey))
        {
            problem.Extensions[CommerceHubProblemDetailsFactory.TraceIdKey] = httpContext.TraceIdentifier;
        }
    }

    private static string? TryGetDetailMessage(object? value)
    {
        if (value is null)
        {
            return null;
        }

        if (value is string text)
        {
            return text;
        }

        var messageProperty = value.GetType().GetProperty("message")
            ?? value.GetType().GetProperty("Message");

        return messageProperty?.GetValue(value) as string;
    }
}