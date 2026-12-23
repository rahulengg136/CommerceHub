using CommerceHub.Contracts.ServiceDiscovery;

namespace OrderService.Infrastructure;

public sealed class DownstreamServiceOptions
{
    public const string SectionName = "DownstreamServices";

    public string CartService { get; set; } =
        DockerComposeServiceDiscovery.BaseUrl(DockerComposeServiceDiscovery.CartService);

    public string InventoryService { get; set; } =
        DockerComposeServiceDiscovery.BaseUrl(DockerComposeServiceDiscovery.InventoryService);

    public string ProductService { get; set; } =
        DockerComposeServiceDiscovery.BaseUrl(DockerComposeServiceDiscovery.ProductService);

    public int TimeoutSeconds { get; set; } = 10;
}