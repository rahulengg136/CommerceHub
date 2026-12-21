using OrderService.DTOs;
using OrderService.Interfaces;

namespace OrderService.Services;

public sealed class OrderQueryService : IOrderQueryService
{
    private readonly IOrderStore _orderStore;

    public OrderQueryService(IOrderStore orderStore)
    {
        _orderStore = orderStore;
    }

    public Task<OrderResponse?> GetOrderAsync(Guid customerId, Guid orderId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (!_orderStore.TryGet(orderId, out var order) || order is null || order.CustomerId != customerId)
        {
            return Task.FromResult<OrderResponse?>(null);
        }

        return Task.FromResult<OrderResponse?>(OrderMapper.ToResponse(order));
    }

    public Task<IReadOnlyList<OrderResponse>> GetOrdersForCustomerAsync(
        Guid customerId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<OrderResponse> orders = _orderStore
            .GetByCustomer(customerId)
            .Select(OrderMapper.ToResponse)
            .ToList();
        return Task.FromResult(orders);
    }
}