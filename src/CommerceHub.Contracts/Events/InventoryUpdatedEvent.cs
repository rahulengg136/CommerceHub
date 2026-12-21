using CommerceHub.Contracts.Models;

namespace CommerceHub.Contracts.Events;

public sealed class InventoryUpdatedEvent : IntegrationEvent
{
    public Inventory Inventory { get; set; } = new();

    public string ChangeReason { get; set; } = string.Empty;
}