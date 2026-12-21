using System.ComponentModel.DataAnnotations;

namespace InventoryService.DTOs;

public sealed class ReduceInventoryRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Reduction quantity must be at least 1.")]
    public int Quantity { get; set; }
}