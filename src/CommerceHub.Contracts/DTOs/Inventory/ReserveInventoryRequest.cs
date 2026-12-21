namespace CommerceHub.Contracts.DTOs.Inventory;

public sealed class ReserveInventoryRequest
{
    public Guid ProductId { get; set; }

    public Guid? VariantId { get; set; }

    public int Quantity { get; set; }

    public Guid? OrderId { get; set; }
}