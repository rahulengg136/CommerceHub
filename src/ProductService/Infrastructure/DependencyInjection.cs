using Microsoft.Extensions.Options;
using ProductService.Infrastructure.Clients;
using ProductService.Interfaces;
using ProductService.Services;

namespace ProductService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DownstreamServiceOptions>(configuration.GetSection(DownstreamServiceOptions.SectionName));

        services.AddSingleton<IProductCatalogStore, InMemoryProductCatalogStore>();
        services.AddScoped<IProductCatalogService, ProductCatalogService>();

        services.AddHttpClient(HttpClientNames.ProductDetailsService, (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<DownstreamServiceOptions>>().Value;
            client.BaseAddress = new Uri(options.ProductDetailsService.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        services.AddHttpClient(HttpClientNames.InventoryService, (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<DownstreamServiceOptions>>().Value;
            client.BaseAddress = new Uri(options.InventoryService.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        services.AddScoped<IProductDetailsServiceClient, ProductDetailsServiceClient>();
        services.AddScoped<IInventoryServiceClient, InventoryServiceClient>();

        return services;
    }
}