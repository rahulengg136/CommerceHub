using ApiGateway.Infrastructure;
using CommerceHub.Contracts.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace ApiGateway.Controllers;

[ApiController]
[Authorize(Policy = CommerceHubAuthorizationPolicies.AuthenticatedUser)]
[Route("api/gateway")]
[Produces("application/json")]
public sealed class GatewayRoutesController : ControllerBase
{
    private readonly IWebHostEnvironment _environment;
    private readonly DownstreamServicesOptions _downstream;
    private readonly IConfiguration _configuration;

    public GatewayRoutesController(
        IWebHostEnvironment environment,
        IOptions<DownstreamServicesOptions> downstream,
        IConfiguration configuration)
    {
        _environment = environment;
        _downstream = downstream.Value;
        _configuration = configuration;
    }

    /// <summary>Public route catalogue and single entry-point base URL for external consumers.</summary>
    [HttpGet("routes")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetRoutes()
    {
        var publicBase = $"{Request.Scheme}://{Request.Host}";

        var routes = _configuration
            .GetSection("ReverseProxy:Routes")
            .GetChildren()
            .Select(r => new
            {
                routeId = r.Key,
                clusterId = r["ClusterId"],
                path = r.GetSection("Match")["Path"],
                methods = r.GetSection("Match:Methods").Get<string[]>()
                    ?? ReverseProxyServiceExtensions.GetSupportedApiMethods().ToArray(),
            })
            .OrderBy(r => r.path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (_environment.IsDevelopment())
        {
            return Ok(new
            {
                entryPoint = publicBase,
                clientFacingApiPrefix = $"{publicBase}/api",
                note = "External clients should call only this gateway. Microservice hosts are internal downstream targets.",
                supportedMethods = ReverseProxyServiceExtensions.GetSupportedApiMethods(),
                routes,
                internalDownstreamAddresses = new
                {
                    _downstream.ProductService,
                    _downstream.ProductDetailsService,
                    _downstream.InventoryService,
                    _downstream.CartService,
                    _downstream.OrderService,
                },
            });
        }

        return Ok(new
        {
            entryPoint = publicBase,
            clientFacingApiPrefix = $"{publicBase}/api",
            note = "External clients should call only this gateway.",
            supportedMethods = ReverseProxyServiceExtensions.GetSupportedApiMethods(),
            routes,
        });
    }
}