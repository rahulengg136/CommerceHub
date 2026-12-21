using System.ComponentModel.DataAnnotations;

namespace InventoryService.DTOs;

public sealed class UpdateInventoryRequest
{
    [Range(0, int.MaxValue, ErrorMessage = "Quantity cannot be negative.")]
    public int Quantity { get; set; }
}