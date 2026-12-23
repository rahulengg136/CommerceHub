using CommerceHub.AspNetCore.Errors;

namespace CommerceHub.AspNetCore.Security;

/// <summary>Requires a valid JWT for gateway-proxied business APIs (defense in depth before YARP).</summary>
public sealed class GatewayApiAuthorizationMiddleware
{
    private static readonly string[] AnonymousPrefixes =
    [
        "/swagger",
        "/api/health",
        "/api/auth",
    ];

    private readonly RequestDelegate _next;

    public GatewayApiAuthorizationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;

        if (AnonymousPrefixes.Any(prefix => path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase)))
        {
            await _next(context);
            return;
        }

        if (path.StartsWithSegments("/api", StringComparison.OrdinalIgnoreCase)
            && context.User.Identity?.IsAuthenticated != true)
        {
            var problem = CommerceHubProblemDetailsFactory.Create(
                context,
                StatusCodes.Status401Unauthorized,
                "Unauthorized",
                "A valid Bearer token is required for CommerceHub APIs.");

            await CommerceHubProblemDetailsFactory.WriteAsync(context, problem);
            return;
        }

        await _next(context);
    }
}