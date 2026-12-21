namespace OrderService.Infrastructure;

public sealed class DownstreamServiceOptions
{
    public const string SectionName = "DownstreamServices";

    public string CartService { get; set; } = "http://localhost:5086";

    public string InventoryService { get; set; } = "http://localhost:5222";

    public string ProductService { get; set; } = "http://localhost:5043";

    public int TimeoutSeconds { get; set; } = 10;
}