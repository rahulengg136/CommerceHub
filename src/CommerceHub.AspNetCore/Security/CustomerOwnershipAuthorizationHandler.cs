using System.Security.Claims;
using CommerceHub.Contracts.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;

namespace CommerceHub.AspNetCore.Security;

public sealed class CustomerOwnershipRequirement : IAuthorizationRequirement;

public sealed class CustomerOwnershipAuthorizationHandler : AuthorizationHandler<CustomerOwnershipRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CustomerOwnershipRequirement requirement)
    {
        if (!context.User.IsInRole(CommerceHubRoles.Customer))
        {
            return Task.CompletedTask;
        }

        if (context.Resource is not HttpContext httpContext)
        {
            return Task.CompletedTask;
        }

        if (httpContext.GetRouteValue("customerId") is not string routeCustomerId
            || !Guid.TryParse(routeCustomerId, out var resourceCustomerId))
        {
            return Task.CompletedTask;
        }

        var claimValue = context.User.FindFirst(CommerceHubClaims.CustomerId)?.Value
            ?? context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (claimValue is not null
            && Guid.TryParse(claimValue, out var tokenCustomerId)
            && tokenCustomerId == resourceCustomerId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}