namespace CommerceHub.Contracts.DTOs.Inventory;

public sealed class AdjustInventoryRequest
{
    public Guid ProductId { get; set; }

    public Guid? VariantId { get; set; }

    public int QuantityDelta { get; set; }

    public string ChangeReason { get; set; } = string.Empty;
}