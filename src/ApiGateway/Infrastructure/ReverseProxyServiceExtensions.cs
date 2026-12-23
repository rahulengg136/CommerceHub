namespace ApiGateway.Infrastructure;

public static class ReverseProxyServiceExtensions
{
    private static readonly string[] SupportedApiMethods =
    [
        "GET", "POST", "PUT", "DELETE", "PATCH", "HEAD", "OPTIONS",
    ];

    public static IServiceCollection AddCommerceHubReverseProxy(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddReverseProxy()
            .LoadFromConfig(configuration.GetSection("ReverseProxy"))
            .AddConfigFilter<DownstreamClusterAddressFilter>()
            .ConfigureHttpClient(static (_, handler) =>
            {
                handler.AllowAutoRedirect = false;
                handler.UseCookies = false;
                handler.ConnectTimeout = TimeSpan.FromSeconds(15);
                handler.ActivityHeadersPropagator = null;
            });

        services.AddOptions<DownstreamServicesOptions>()
            .Bind(configuration.GetSection(DownstreamServicesOptions.SectionName))
            .Validate(
                o => !string.IsNullOrWhiteSpace(o.ProductService)
                     && !string.IsNullOrWhiteSpace(o.ProductDetailsService)
                     && !string.IsNullOrWhiteSpace(o.InventoryService)
                     && !string.IsNullOrWhiteSpace(o.CartService)
                     && !string.IsNullOrWhiteSpace(o.OrderService),
                "All DownstreamServices base addresses must be configured.")
            .ValidateOnStart();

        return services;
    }

    public static IReadOnlyList<string> GetSupportedApiMethods() => SupportedApiMethods;
}

public sealed class DownstreamServicesOptions
{
    public const string SectionName = "DownstreamServices";

    public string ProductService { get; set; } = "";
    public string ProductDetailsService { get; set; } = "";
    public string InventoryService { get; set; } = "";
    public string CartService { get; set; } = "";
    public string OrderService { get; set; } = "";
}