using OrderService.Infrastructure.Clients;

namespace OrderService.Interfaces;

public interface ICartServiceClient
{
    Task<CartSnapshot?> GetCartAsync(Guid customerId, CancellationToken cancellationToken = default);

    Task<bool> ClearCartAsync(Guid customerId, CancellationToken cancellationToken = default);
}