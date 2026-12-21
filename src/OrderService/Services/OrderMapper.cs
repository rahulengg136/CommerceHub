using OrderService.DTOs;
using OrderService.Models;

namespace OrderService.Services;

internal static class OrderMapper
{
    public static OrderResponse ToResponse(Order order) =>
        new()
        {
            OrderId = order.OrderId,
            CustomerId = order.CustomerId,
            Status = order.Status,
            TotalAmount = order.TotalAmount,
            Currency = order.Currency,
            PlacedAt = order.PlacedAt,
            Lines = order.Lines.Select(l => new OrderLineDto
            {
                OrderItemId = l.OrderItemId,
                ProductId = l.ProductId,
                ProductName = l.ProductName,
                Size = l.Size,
                Design = l.Design,
                Quantity = l.Quantity,
                UnitPrice = l.UnitPrice,
                LineTotal = l.LineTotal,
                Currency = l.Currency,
            }).ToList(),
        };
}