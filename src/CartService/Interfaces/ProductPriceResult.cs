namespace CartService.Interfaces;

public sealed class ProductPriceResult
{
    public bool Success { get; init; }

    public bool NotFound { get; init; }

    public bool Unavailable { get; init; }

    public string? ProductName { get; init; }

    public decimal UnitPrice { get; init; }

    public string Currency { get; init; } = "USD";

    public string? ErrorMessage { get; init; }

    public static ProductPriceResult Found(string name, decimal unitPrice, string currency) =>
        new() { Success = true, ProductName = name, UnitPrice = unitPrice, Currency = currency };

    public static ProductPriceResult Missing() => new() { NotFound = true, ErrorMessage = "Product not found." };

    public static ProductPriceResult Inactive() =>
        new() { NotFound = true, ErrorMessage = "Product is not available." };

    public static ProductPriceResult NoPrice() =>
        new() { Unavailable = true, ErrorMessage = "Product price is not available." };

    public static ProductPriceResult ServiceUnavailable(string? message = null) =>
        new() { Unavailable = true, ErrorMessage = message ?? "Product Service is unavailable." };
}