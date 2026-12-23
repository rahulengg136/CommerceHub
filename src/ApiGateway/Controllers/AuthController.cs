using CommerceHub.AspNetCore.Security;
using CommerceHub.Contracts.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApiGateway.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly ICommerceHubJwtTokenFactory _tokenFactory;
    private readonly IWebHostEnvironment _environment;

    public AuthController(ICommerceHubJwtTokenFactory tokenFactory, IWebHostEnvironment environment)
    {
        _tokenFactory = tokenFactory;
        _environment = environment;
    }

    /// <summary>Issues signed JWTs for local/testing (Development only).</summary>
    [AllowAnonymous]
    [HttpPost("token")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
  [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public ActionResult<TokenResponse> CreateToken([FromBody] TokenRequest request)
    {
        if (!_environment.IsDevelopment())
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = "Token endpoint is disabled outside Development." });
        }

        if (string.IsNullOrWhiteSpace(request.Subject))
        {
            return BadRequest(new { message = "subject is required." });
        }

        var role = request.Role?.Trim();
        if (string.IsNullOrWhiteSpace(role))
        {
            return BadRequest(new { message = "role is required (Admin, Customer, or Service)." });
        }

        if (role.Equals(CommerceHubRoles.Customer, StringComparison.OrdinalIgnoreCase) && request.CustomerId is null)
        {
            return BadRequest(new { message = "customerId is required for Customer tokens." });
        }

        var normalizedRole = role switch
        {
            _ when role.Equals(CommerceHubRoles.Admin, StringComparison.OrdinalIgnoreCase) => CommerceHubRoles.Admin,
            _ when role.Equals(CommerceHubRoles.Customer, StringComparison.OrdinalIgnoreCase) => CommerceHubRoles.Customer,
            _ when role.Equals(CommerceHubRoles.Service, StringComparison.OrdinalIgnoreCase) => CommerceHubRoles.Service,
            _ => null,
        };

        if (normalizedRole is null)
        {
            return BadRequest(new { message = "Unsupported role." });
        }

        var token = _tokenFactory.CreateToken(
            request.Subject.Trim(),
            [normalizedRole],
            request.CustomerId,
            request.ExpiryMinutes);

        return Ok(new TokenResponse(token, normalizedRole, request.CustomerId, request.ExpiryMinutes ?? 60));
    }

    public sealed record TokenRequest(
        string Subject,
        string Role,
        Guid? CustomerId = null,
        int? ExpiryMinutes = null);

    public sealed record TokenResponse(
        string AccessToken,
        string Role,
        Guid? CustomerId,
        int ExpiresInMinutes);
}