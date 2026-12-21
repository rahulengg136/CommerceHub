using CommerceHub.Contracts.Models;

namespace CommerceHub.Contracts.Events;

public sealed class ProductCreatedEvent : IntegrationEvent
{
    public Product Product { get; set; } = new();
}