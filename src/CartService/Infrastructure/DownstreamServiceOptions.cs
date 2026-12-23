using CommerceHub.Contracts.ServiceDiscovery;

namespace CartService.Infrastructure;

public sealed class DownstreamServiceOptions
{
    public const string SectionName = "DownstreamServices";

    public string ProductService { get; set; } =
        DockerComposeServiceDiscovery.BaseUrl(DockerComposeServiceDiscovery.ProductService);

    public int TimeoutSeconds { get; set; } = 5;
}