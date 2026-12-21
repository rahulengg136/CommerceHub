using CartService.DTOs;

namespace CartService.Interfaces;

public interface ICartService
{
    Task<CartResponse> GetCartAsync(Guid customerId, CancellationToken cancellationToken = default);

    Task<(bool Success, CartResponse? Cart, string? Error, int StatusCode)> AddItemAsync(
        Guid customerId,
        AddCartItemRequest request,
        CancellationToken cancellationToken = default);

    Task<(bool Success, CartResponse? Cart, string? Error, int StatusCode)> UpdateItemAsync(
        Guid customerId,
        Guid productId,
        UpdateCartItemRequest request,
        CancellationToken cancellationToken = default);

    Task<(bool Success, CartResponse? Cart, string? Error, int StatusCode)> RemoveItemAsync(
        Guid customerId,
        Guid productId,
        CancellationToken cancellationToken = default);

    Task<CartResponse> ClearCartAsync(Guid customerId, CancellationToken cancellationToken = default);
}