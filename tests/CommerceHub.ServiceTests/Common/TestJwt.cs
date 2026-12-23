using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CommerceHub.Contracts.Security;
using Microsoft.IdentityModel.Tokens;

namespace CommerceHub.ServiceTests.Common;

internal static class TestJwt
{
    public const string Issuer = "CommerceHub";
    public const string Audience = "CommerceHub.Api";
    public const string SigningKey = "CommerceHubDevSigningKey-MustBe32CharsOrMore!";

    public static string CreateAdminToken() =>
        CreateToken(CommerceHubRoles.Admin, subject: "test-admin");

    public static string CreateCustomerToken(Guid customerId) =>
        CreateToken(CommerceHubRoles.Customer, subject: "test-customer", customerId: customerId);

    private static string CreateToken(string role, string subject, Guid? customerId = null)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, subject),
            new(ClaimTypes.Role, role),
        };

        if (customerId is not null)
        {
            claims.Add(new Claim(CommerceHubClaims.CustomerId, customerId.Value.ToString()));
        }

        var creds = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SigningKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            Issuer,
            Audience,
            claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}