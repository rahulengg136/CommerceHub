using Yarp.ReverseProxy.Configuration;

namespace ApiGateway.Infrastructure;

/// <summary>
/// Overrides YARP cluster destination addresses from <c>DownstreamServices</c> configuration.
/// </summary>
internal sealed class DownstreamClusterAddressFilter : IProxyConfigFilter
{
    private readonly IConfiguration _configuration;

    private static readonly Dictionary<string, string> ClusterToConfigKey =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["product-cluster"] = "ProductService",
            ["product-details-cluster"] = "ProductDetailsService",
            ["inventory-cluster"] = "InventoryService",
            ["cart-cluster"] = "CartService",
            ["order-cluster"] = "OrderService",
        };

    public DownstreamClusterAddressFilter(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public ValueTask<ClusterConfig> ConfigureClusterAsync(
        ClusterConfig cluster,
        CancellationToken cancellationToken)
    {
        if (!ClusterToConfigKey.TryGetValue(cluster.ClusterId, out var configKey))
        {
            return new ValueTask<ClusterConfig>(cluster);
        }

        var address = _configuration[$"DownstreamServices:{configKey}"];
        if (string.IsNullOrWhiteSpace(address))
        {
            return new ValueTask<ClusterConfig>(cluster);
        }

        var normalized = address.TrimEnd('/') + "/";
        var destinations = new Dictionary<string, DestinationConfig>(StringComparer.OrdinalIgnoreCase)
        {
            ["primary"] = new() { Address = normalized },
        };

        return new ValueTask<ClusterConfig>(cluster with { Destinations = destinations });
    }

    public ValueTask<RouteConfig> ConfigureRouteAsync(
        RouteConfig route,
        ClusterConfig? cluster,
        CancellationToken cancellationToken) =>
        new(route);
}