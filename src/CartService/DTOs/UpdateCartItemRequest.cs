using System.ComponentModel.DataAnnotations;

namespace CartService.DTOs;

public sealed class UpdateCartItemRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; }
}