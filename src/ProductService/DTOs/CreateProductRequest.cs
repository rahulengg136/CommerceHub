using System.ComponentModel.DataAnnotations;

namespace ProductService.DTOs;

public sealed class CreateProductRequest
{
    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string Category { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Summary { get; set; }
}