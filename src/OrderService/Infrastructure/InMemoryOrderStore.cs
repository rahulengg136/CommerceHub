using System.Collections.Concurrent;
using OrderService.Interfaces;
using OrderService.Models;

namespace OrderService.Infrastructure;

public sealed class InMemoryOrderStore : IOrderStore
{
    private readonly ConcurrentDictionary<Guid, Order> _orders = new();

    public bool TryAdd(Order order) => _orders.TryAdd(order.OrderId, order);

    public bool TryGet(Guid orderId, out Order? order) => _orders.TryGetValue(orderId, out order);

    public IReadOnlyList<Order> GetByCustomer(Guid customerId) =>
        _orders.Values
            .Where(o => o.CustomerId == customerId)
            .OrderByDescending(o => o.PlacedAt)
            .ToList();
}