using CommerceHub.AspNetCore.Security;
using CommerceHub.Contracts.ServiceDiscovery;
using CommerceHub.Messaging;
using Microsoft.Extensions.Options;
using OrderService.Checkout;
using OrderService.Infrastructure.Clients;
using OrderService.Infrastructure.Messaging;
using OrderService.Interfaces;
using OrderService.Services;

namespace OrderService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DownstreamServiceOptions>()
            .Bind(configuration.GetSection(DownstreamServiceOptions.SectionName))
            .Validate(
                o => ServiceEndpointValidation.IsValidHttpBaseUrl(o.CartService)
                     && ServiceEndpointValidation.IsValidHttpBaseUrl(o.InventoryService)
                     && ServiceEndpointValidation.IsValidHttpBaseUrl(o.ProductService),
                "DownstreamServices must contain valid HTTP base URLs for Cart, Inventory, and Product.")
            .ValidateOnStart();
        services.AddCommerceHubRabbitMq(configuration);

        services.AddSingleton<IOrderStore, InMemoryOrderStore>();
        services.AddScoped<IOrderQueryService, OrderQueryService>();
        services.AddScoped<ICheckoutOrchestrator, CheckoutOrchestrator>();
        services.AddScoped<ICheckoutCompensator, CheckoutCompensator>();
        services.AddSingleton<IIntegrationEventPublisher, OrderIntegrationEventPublisher>();

        services.AddHttpClient(HttpClientNames.CartService, (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<DownstreamServiceOptions>>().Value;
            client.BaseAddress = new Uri(options.CartService.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        })
        .ForwardInboundAuthorization();

        services.AddHttpClient(HttpClientNames.InventoryService, (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<DownstreamServiceOptions>>().Value;
            client.BaseAddress = new Uri(options.InventoryService.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        services.AddHttpClient(HttpClientNames.ProductService, (sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<DownstreamServiceOptions>>().Value;
            client.BaseAddress = new Uri(options.ProductService.TrimEnd('/') + "/");
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        services.AddScoped<ICartServiceClient, CartServiceClient>();
        services.AddScoped<IInventoryServiceClient, InventoryServiceClient>();
        services.AddScoped<IProductCatalogClient, ProductCatalogClient>();

        return services;
    }
}