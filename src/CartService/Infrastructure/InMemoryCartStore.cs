using System.Collections.Concurrent;
using CartService.Interfaces;
using CartService.Models;

namespace CartService.Infrastructure;

public sealed class InMemoryCartStore : ICartStore
{
    private readonly ConcurrentDictionary<Guid, CustomerCart> _carts = new();

    public CustomerCart GetOrCreateCart(Guid customerId) =>
        _carts.GetOrAdd(customerId, id =>
        {
            var now = DateTimeOffset.UtcNow;
            return new CustomerCart
            {
                CustomerId = id,
                CreatedAt = now,
                UpdatedAt = now,
            };
        });

    public bool TryGetCart(Guid customerId, out CustomerCart? cart) =>
        _carts.TryGetValue(customerId, out cart);

    public void ClearCart(Guid customerId)
    {
        if (_carts.TryGetValue(customerId, out var cart))
        {
            cart.Items.Clear();
            cart.UpdatedAt = DateTimeOffset.UtcNow;
        }
    }
}