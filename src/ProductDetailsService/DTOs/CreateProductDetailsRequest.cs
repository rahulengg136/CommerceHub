using System.ComponentModel.DataAnnotations;

namespace ProductDetailsService.DTOs;

public sealed class CreateProductDetailsRequest : IValidatableObject
{
    [Required]
    public Guid ProductId { get; set; }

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

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ProductId == Guid.Empty)
        {
            yield return new ValidationResult("ProductId must be a non-empty GUID.", [nameof(ProductId)]);
        }
    }
}