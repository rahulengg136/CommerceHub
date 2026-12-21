using CartService.Models;

namespace CartService.Interfaces;

public interface ICartStore
{
    CustomerCart GetOrCreateCart(Guid customerId);

    bool TryGetCart(Guid customerId, out CustomerCart? cart);

    void ClearCart(Guid customerId);
}