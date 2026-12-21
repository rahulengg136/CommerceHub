namespace CommerceHub.Contracts.DTOs.Products;

public sealed class UpdateProductRequest
{
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}