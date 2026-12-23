using CommerceHub.AspNetCore.Security;
using CartService.Infrastructure.Clients;
using CartService.Interfaces;
using CartService.Services;
using CommerceHub.Contracts.ServiceDiscovery;
using Microsoft.Extensions.Options;

namespace CartService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DownstreamServiceOptions>()
            .Bind(configuration.GetSection(DownstreamServiceOptions.SectionName))
            .Validate(
                o => ServiceEndpointValidation.IsValidHttpBaseUrl(o.ProductService),
                "DownstreamServices must contain a valid HTTP base URL for Product Service.")
            .ValidateOnStart();

        services.AddSingleton<ICartStore, InMemoryCartStore>();
        services.AddScoped<ICartService, CartManager>();

        services.AddHttpClient(HttpClientNames.ProductService, (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<DownstreamServiceOptions>>().Value;
            client.BaseAddress = new Uri(options.ProductService.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        })
        .ForwardInboundAuthorization();

        services.AddScoped<IProductCatalogClient, ProductCatalogClient>();

        return services;
    }
}