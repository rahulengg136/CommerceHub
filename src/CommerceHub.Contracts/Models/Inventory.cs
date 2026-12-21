namespace CommerceHub.Contracts.Models;

public sealed class Inventory
{
    public Guid SkuId { get; set; }

    public Guid ProductId { get; set; }

    public Guid? VariantId { get; set; }

    public int QuantityOnHand { get; set; }

    public int QuantityReserved { get; set; }

    public int QuantityAvailable => Math.Max(0, QuantityOnHand - QuantityReserved);

    public DateTimeOffset UpdatedAt { get; set; }
}