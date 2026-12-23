using System.Security.Claims;
using System.Text;
using CommerceHub.AspNetCore.Errors;
using CommerceHub.Contracts.Security;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace CommerceHub.AspNetCore.Security;

public static class CommerceHubAuthenticationExtensions
{
    public static IServiceCollection AddCommerceHubAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<CommerceHubJwtOptions>()
            .Bind(configuration.GetSection(CommerceHubJwtOptions.SectionName))
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.SigningKey) && o.SigningKey.Length >= 32,
                "Authentication:Jwt:SigningKey must be at least 32 characters.")
            .ValidateOnStart();

        services.AddSingleton<ICommerceHubJwtTokenFactory, CommerceHubJwtTokenFactory>();
        services.AddSingleton<IPostConfigureOptions<CommerceHubJwtOptions>, DevelopmentServiceTokenPostConfigure>();
        services.AddSingleton<IAuthorizationHandler, CustomerOwnershipAuthorizationHandler>();
        services.AddTransient<AuthorizationHeaderForwardingHandler>();
        services.AddTransient<ServiceAuthorizationDelegatingHandler>();

        var jwtSection = configuration.GetSection(CommerceHubJwtOptions.SectionName);
        var signingKey = jwtSection["SigningKey"] ?? "";
        var issuer = jwtSection["Issuer"] ?? "CommerceHub";
        var audience = jwtSection["Audience"] ?? "CommerceHub.Api";

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = issuer,
                    ValidateAudience = true,
                    ValidAudience = audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                    ValidateLifetime = true,
                    RoleClaimType = ClaimTypes.Role,
                    NameClaimType = ClaimTypes.NameIdentifier,
                };

                options.Events = new JwtBearerEvents
                {
                    OnChallenge = async context =>
                    {
                        context.HandleResponse();
                        await WriteAuthProblemAsync(
                            context.HttpContext,
                            StatusCodes.Status401Unauthorized,
                            "Unauthorized",
                            "A valid Bearer token is required.");
                    },
                    OnForbidden = context => WriteAuthProblemAsync(
                        context.HttpContext,
                        StatusCodes.Status403Forbidden,
                        "Forbidden",
                        "You are not allowed to access this resource."),
                };
            });

        services.AddAuthorization(options =>
        {
            options.AddPolicy(
                CommerceHubAuthorizationPolicies.AdminOnly,
                policy => policy.RequireRole(CommerceHubRoles.Admin));

            options.AddPolicy(
                CommerceHubAuthorizationPolicies.CatalogReader,
                policy => policy.RequireRole(
                    CommerceHubRoles.Admin,
                    CommerceHubRoles.Customer,
                    CommerceHubRoles.Service));

            options.AddPolicy(
                CommerceHubAuthorizationPolicies.CustomerOnly,
                policy => policy.RequireRole(CommerceHubRoles.Customer));

            options.AddPolicy(
                CommerceHubAuthorizationPolicies.CustomerResource,
                policy => policy
                    .RequireRole(CommerceHubRoles.Customer)
                    .AddRequirements(new CustomerOwnershipRequirement()));

            options.AddPolicy(
                CommerceHubAuthorizationPolicies.InventoryOperator,
                policy => policy.RequireRole(CommerceHubRoles.Admin, CommerceHubRoles.Service));

            options.AddPolicy(
                CommerceHubAuthorizationPolicies.AuthenticatedUser,
                policy => policy.RequireAuthenticatedUser());
        });

        return services;
    }

    public static IServiceCollection AddCommerceHubServiceHttpClients(this IServiceCollection services)
    {
        services.ConfigureHttpClientDefaults(http =>
        {
            http.AddHttpMessageHandler<ServiceAuthorizationDelegatingHandler>();
        });

        return services;
    }

    /// <summary>Propagates inbound caller JWT on named HttpClient pipelines (e.g. cart reads scoped by customer).</summary>
    public static IHttpClientBuilder ForwardInboundAuthorization(this IHttpClientBuilder builder) =>
        builder.AddHttpMessageHandler<AuthorizationHeaderForwardingHandler>();

    public static WebApplication UseCommerceHubAuthentication(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    private static async Task WriteAuthProblemAsync(
        HttpContext httpContext,
        int statusCode,
        string title,
        string detail)
    {
        if (httpContext.Response.HasStarted)
        {
            return;
        }

        var problem = CommerceHubProblemDetailsFactory.Create(httpContext, statusCode, title, detail);
        await CommerceHubProblemDetailsFactory.WriteAsync(httpContext, problem);
    }
}