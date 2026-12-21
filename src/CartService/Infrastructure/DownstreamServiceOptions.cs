namespace CartService.Infrastructure;

public sealed class DownstreamServiceOptions
{
    public const string SectionName = "DownstreamServices";

    public string ProductService { get; set; } = "http://localhost:5043";

    public int TimeoutSeconds { get; set; } = 5;
}