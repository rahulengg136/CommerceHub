using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CommerceHub.Contracts.Security;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CommerceHub.AspNetCore.Security;

public interface ICommerceHubJwtTokenFactory
{
    string CreateToken(string subject, IReadOnlyCollection<string> roles, Guid? customerId = null, int? expiryMinutes = null);
}

public sealed class CommerceHubJwtTokenFactory : ICommerceHubJwtTokenFactory
{
    private readonly CommerceHubJwtOptions _options;

    public CommerceHubJwtTokenFactory(IOptions<CommerceHubJwtOptions> options)
    {
        _options = options.Value;
    }

    public string CreateToken(
        string subject,
        IReadOnlyCollection<string> roles,
        Guid? customerId = null,
        int? expiryMinutes = null)
    {
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));
        var credentials = new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, subject),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
        };

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        if (customerId is not null && customerId != Guid.Empty)
        {
            claims.Add(new Claim(CommerceHubClaims.CustomerId, customerId.Value.ToString()));
        }

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(expiryMinutes ?? _options.ExpiryMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}