namespace CommerceHub.Contracts.DTOs.Products;

public sealed class CreateProductRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}