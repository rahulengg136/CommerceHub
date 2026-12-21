using System.ComponentModel.DataAnnotations;

namespace InventoryService.DTOs;

public sealed class AddInventoryRequest : IValidatableObject
{
    [Required]
    public Guid ProductId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1 when adding stock.")]
    public int Quantity { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ProductId == Guid.Empty)
        {
            yield return new ValidationResult("ProductId must be a non-empty GUID.", [nameof(ProductId)]);
        }
    }
}