using OrderService.DTOs;

namespace OrderService.Interfaces;

public interface IOrderQueryService
{
    Task<OrderResponse?> GetOrderAsync(Guid customerId, Guid orderId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrderResponse>> GetOrdersForCustomerAsync(
        Guid customerId,
        CancellationToken cancellationToken = default);
}