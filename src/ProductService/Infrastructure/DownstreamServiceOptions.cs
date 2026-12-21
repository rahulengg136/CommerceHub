namespace ProductService.Infrastructure;

public sealed class DownstreamServiceOptions
{
    public const string SectionName = "DownstreamServices";

    public string ProductDetailsService { get; set; } = "http://localhost:5095";

    public string InventoryService { get; set; } = "http://localhost:5222";

    public int TimeoutSeconds { get; set; } = 5;
}