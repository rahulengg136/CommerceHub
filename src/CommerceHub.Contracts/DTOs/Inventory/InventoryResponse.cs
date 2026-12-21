namespace CommerceHub.Contracts.DTOs.Inventory;

public sealed class InventoryResponse
{
    public Guid SkuId { get; set; }

    public Guid ProductId { get; set; }

    public Guid? VariantId { get; set; }

    public int QuantityOnHand { get; set; }

    public int QuantityReserved { get; set; }

    public int QuantityAvailable { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}