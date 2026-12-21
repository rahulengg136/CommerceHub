namespace CommerceHub.Contracts.DTOs.Orders;

public sealed class GetOrdersRequest
{
    public Guid CustomerId { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;
}