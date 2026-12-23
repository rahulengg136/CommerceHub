using CommerceHub.AspNetCore.Security;
using CommerceHub.Contracts.ServiceDiscovery;
using Microsoft.Extensions.Options;
using ProductService.Infrastructure.Clients;
using ProductService.Interfaces;
using ProductService.Services;

namespace ProductService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DownstreamServiceOptions>()
            .Bind(configuration.GetSection(DownstreamServiceOptions.SectionName))
            .Validate(
                o => ServiceEndpointValidation.IsValidHttpBaseUrl(o.ProductDetailsService)
                     && ServiceEndpointValidation.IsValidHttpBaseUrl(o.InventoryService),
                "DownstreamServices must contain valid HTTP base URLs for Product Details and Inventory.")
            .ValidateOnStart();

        services.AddSingleton<IProductCatalogStore, InMemoryProductCatalogStore>();
        services.AddScoped<IProductCatalogService, ProductCatalogService>();

        services.AddHttpClient(HttpClientNames.ProductDetailsService, (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<DownstreamServiceOptions>>().Value;
            client.BaseAddress = new Uri(options.ProductDetailsService.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        })
        .ForwardInboundAuthorization();

        services.AddHttpClient(HttpClientNames.InventoryService, (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<DownstreamServiceOptions>>().Value;
            client.BaseAddress = new Uri(options.InventoryService.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        })
        .ForwardInboundAuthorization();

        services.AddScoped<IProductDetailsServiceClient, ProductDetailsServiceClient>();
        services.AddScoped<IInventoryServiceClient, InventoryServiceClient>();

        return services;
    }
}