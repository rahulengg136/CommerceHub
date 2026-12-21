using System.ComponentModel.DataAnnotations;

namespace CartService.DTOs;

public sealed class AddCartItemRequest : IValidatableObject
{
    [Required]
    public Guid ProductId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ProductId == Guid.Empty)
        {
            yield return new ValidationResult("ProductId must be a non-empty GUID.", [nameof(ProductId)]);
        }
    }
}