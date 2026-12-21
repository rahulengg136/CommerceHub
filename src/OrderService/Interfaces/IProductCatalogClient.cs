namespace OrderService.Interfaces;

public interface IProductCatalogClient
{
    Task<ProductValidationResult> ValidateProductAsync(Guid productId, CancellationToken cancellationToken = default);
}

public sealed class ProductValidationResult
{
    public bool IsValid { get; init; }

    public bool NotFound { get; init; }

    public string? ProductName { get; init; }

    public string? Size { get; init; }

    public string? Design { get; init; }

    public string? ErrorMessage { get; init; }

    public static ProductValidationResult Valid(string name, string? size, string? design) =>
        new() { IsValid = true, ProductName = name, Size = size, Design = design };

    public static ProductValidationResult Invalid(string message, bool notFound = false) =>
        new() { IsValid = false, NotFound = notFound, ErrorMessage = message };
}