using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CommerceHub.Contracts.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CommerceHub.AspNetCore.Security;

/// <summary>
/// Auto-issues a Service JWT for outbound inter-service HTTP when <see cref="CommerceHubJwtOptions.ServiceToken"/> is not configured.
/// </summary>
internal sealed class DevelopmentServiceTokenPostConfigure : IPostConfigureOptions<CommerceHubJwtOptions>
{
    public void PostConfigure(string? name, CommerceHubJwtOptions options)
    {
        if (!string.IsNullOrWhiteSpace(options.ServiceToken)
            || string.IsNullOrWhiteSpace(options.SigningKey))
        {
            return;
        }

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: options.Issuer,
            audience: options.Audience,
            claims:
            [
                new Claim(JwtRegisteredClaimNames.Sub, "commercehub-service"),
                new Claim(ClaimTypes.Role, CommerceHubRoles.Service),
            ],
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: credentials);

        options.ServiceToken = new JwtSecurityTokenHandler().WriteToken(token);
    }
}