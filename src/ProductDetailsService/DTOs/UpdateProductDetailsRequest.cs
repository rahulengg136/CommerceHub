using System.ComponentModel.DataAnnotations;

namespace ProductDetailsService.DTOs;

public sealed class UpdateProductDetailsRequest
{
    [Required]
    [StringLength(64, MinimumLength = 1)]
    public string Size { get; set; } = string.Empty;

    [Required]
    [StringLength(128, MinimumLength = 1)]
    public string Design { get; set; } = string.Empty;

    [StringLength(2000)]
    public string? Description { get; set; }

    [Range(typeof(decimal), "0.01", "9999999999")]
    public decimal UnitPrice { get; set; }

    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "USD";
}