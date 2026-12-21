namespace CommerceHub.Contracts.DTOs.Inventory;

public sealed class ReserveInventoryResponse
{
    public bool Success { get; set; }

    public Guid? SkuId { get; set; }

    public int ReservedQuantity { get; set; }

    public string? FailureReason { get; set; }
}