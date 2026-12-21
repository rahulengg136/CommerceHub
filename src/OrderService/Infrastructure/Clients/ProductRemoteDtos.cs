namespace OrderService.Infrastructure.Clients;

internal sealed class ProductRemoteDto
{
    public Guid ProductId { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public ProductDetailsRemoteDto? Details { get; set; }
}

internal sealed class ProductDetailsRemoteDto
{
    public string Size { get; set; } = string.Empty;

    public string Design { get; set; } = string.Empty;

    public string FetchStatus { get; set; } = "Ok";
}