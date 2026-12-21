using OrderService.Models;

namespace OrderService.Interfaces;

public interface IOrderStore
{
    bool TryAdd(Order order);

    bool TryGet(Guid orderId, out Order? order);

    IReadOnlyList<Order> GetByCustomer(Guid customerId);
}