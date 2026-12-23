using CommerceHub.Contracts.ServiceDiscovery;

namespace ProductService.Infrastructure;

public sealed class DownstreamServiceOptions
{
    public const string SectionName = "DownstreamServices";

    public string ProductDetailsService { get; set; } =
        DockerComposeServiceDiscovery.BaseUrl(DockerComposeServiceDiscovery.ProductDetailsService);

    public string InventoryService { get; set; } =
        DockerComposeServiceDiscovery.BaseUrl(DockerComposeServiceDiscovery.InventoryService);

    public int TimeoutSeconds { get; set; } = 5;
}