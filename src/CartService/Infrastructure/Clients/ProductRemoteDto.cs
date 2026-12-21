namespace CartService.Infrastructure.Clients;

internal sealed class ProductRemoteDto
{
    public Guid ProductId { get; set; }

    public string Name { get; set; } = string.Empty;

    public bool IsActive { get; set; }

    public ProductDetailsRemoteDto? Details { get; set; }
}

internal sealed class ProductDetailsRemoteDto
{
    public decimal UnitPrice { get; set; }

    public string Currency { get; set; } = "USD";

    public string FetchStatus { get; set; } = "Ok";
}