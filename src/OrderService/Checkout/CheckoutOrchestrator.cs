using CommerceHub.Contracts.Common;
using CommerceHub.Contracts.Events;
using CommerceHub.Contracts.Models;
using OrderService.DTOs;
using OrderService.Infrastructure.Clients;
using OrderService.Interfaces;
using OrderService.Services;
using DomainOrder = OrderService.Models.Order;
using OrderService.Models;

namespace OrderService.Checkout;

public sealed class CheckoutOrchestrator : ICheckoutOrchestrator
{
    private readonly ICartServiceClient _cartClient;
    private readonly IInventoryServiceClient _inventoryClient;
    private readonly IProductCatalogClient _productCatalogClient;
    private readonly IOrderStore _orderStore;
    private readonly IIntegrationEventPublisher _eventPublisher;
    private readonly ICheckoutCompensator _compensator;
    private readonly ILogger<CheckoutOrchestrator> _logger;

    public CheckoutOrchestrator(
        ICartServiceClient cartClient,
        IInventoryServiceClient inventoryClient,
        IProductCatalogClient productCatalogClient,
        IOrderStore orderStore,
        IIntegrationEventPublisher eventPublisher,
        ICheckoutCompensator compensator,
        ILogger<CheckoutOrchestrator> logger)
    {
        _cartClient = cartClient;
        _inventoryClient = inventoryClient;
        _productCatalogClient = productCatalogClient;
        _orderStore = orderStore;
        _eventPublisher = eventPublisher;
        _compensator = compensator;
        _logger = logger;
    }

    public async Task<CheckoutResult> CheckoutAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var context = new CheckoutContext { CustomerId = customerId };

        try
        {
            context.Cart = await _cartClient.GetCartAsync(customerId, cancellationToken);
            if (context.Cart is null)
            {
                return CheckoutResult.Fail("Cart Service is unavailable.", StatusCodes.Status502BadGateway);
            }

            context.Phase = CheckoutPhase.CartLoaded;

            if (context.Cart.Items.Count == 0)
            {
                return CheckoutResult.Fail("Cannot checkout an empty cart.", StatusCodes.Status400BadRequest);
            }

            foreach (var line in context.Cart.Items)
            {
                var productCheck = await _productCatalogClient.ValidateProductAsync(line.ProductId, cancellationToken);
                if (!productCheck.IsValid)
                {
                    return CheckoutResult.Fail(
                        productCheck.ErrorMessage ?? "Product validation failed.",
                        productCheck.NotFound ? StatusCodes.Status404NotFound : StatusCodes.Status400BadRequest);
                }

                var inventory = await _inventoryClient.GetInventoryAsync(line.ProductId, cancellationToken);
                if (inventory is null)
                {
                    return CheckoutResult.Fail(
                        $"No inventory record for product '{line.ProductId}'.",
                        StatusCodes.Status409Conflict);
                }

                if (inventory.QuantityAvailable < line.Quantity)
                {
                    return CheckoutResult.Fail(
                        $"Insufficient stock for product '{line.ProductName}'. Requested {line.Quantity}, available {inventory.QuantityAvailable}.",
                        StatusCodes.Status409Conflict);
                }
            }

            context.Phase = CheckoutPhase.StockValidated;

            foreach (var line in context.Cart.Items)
            {
                var (success, error) = await _inventoryClient.ReduceStockAsync(
                    line.ProductId,
                    line.Quantity,
                    cancellationToken);

                if (!success)
                {
                    context.FailureReason = error;
                    await _compensator.CompensateAsync(context, cancellationToken);
                    return CheckoutResult.Fail(
                        error ?? "Unable to reserve stock.",
                        StatusCodes.Status409Conflict);
                }

                context.CompletedReductions.Add(new StockReductionRecord
                {
                    ProductId = line.ProductId,
                    Quantity = line.Quantity,
                });
            }

            context.Phase = CheckoutPhase.StockReduced;

            var order = await BuildOrderAsync(context, cancellationToken);
            if (!_orderStore.TryAdd(order))
            {
                context.FailureReason = "Duplicate order id.";
                await _compensator.CompensateAsync(context, cancellationToken);
                return CheckoutResult.Fail("Unable to persist order.", StatusCodes.Status500InternalServerError);
            }

            context.Order = order;
            context.Phase = CheckoutPhase.OrderPersisted;

            var cleared = await _cartClient.ClearCartAsync(customerId, cancellationToken);
            if (!cleared)
            {
                _logger.LogWarning("Order {OrderId} created but cart clear failed for customer {CustomerId}", order.OrderId, customerId);
            }
            else
            {
                context.Phase = CheckoutPhase.CartCleared;
            }

            var integrationEvent = BuildOrderPlacedEvent(order);
            try
            {
                await _eventPublisher.PublishOrderPlacedAsync(integrationEvent, cancellationToken);
                context.Phase = CheckoutPhase.EventPublished;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Order {OrderId} was created but OrderPlaced publish failed (outbox/retry recommended)",
                    order.OrderId);
            }

            context.Phase = CheckoutPhase.Completed;
            return CheckoutResult.Ok(OrderMapper.ToResponse(order));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Checkout failed for customer {CustomerId} at phase {Phase}", customerId, context.Phase);
            await _compensator.CompensateAsync(context, cancellationToken);
            return CheckoutResult.Fail("Checkout failed due to an unexpected error.", StatusCodes.Status500InternalServerError);
        }
    }

    private async Task<DomainOrder> BuildOrderAsync(CheckoutContext context, CancellationToken cancellationToken)
    {
        var cart = context.Cart!;
        var lines = new List<OrderLine>();

        foreach (var item in cart.Items)
        {
            var validation = await _productCatalogClient.ValidateProductAsync(item.ProductId, cancellationToken);
            lines.Add(new OrderLine
            {
                OrderItemId = Guid.NewGuid(),
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                Size = validation.Size,
                Design = validation.Design,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                LineTotal = item.LineSubtotal,
                Currency = item.Currency,
            });
        }

        return new DomainOrder
        {
            OrderId = Guid.NewGuid(),
            CustomerId = context.CustomerId,
            Status = OrderStatus.Placed,
            Lines = lines,
            TotalAmount = cart.Subtotal,
            Currency = cart.Currency,
            PlacedAt = DateTimeOffset.UtcNow,
        };
    }

    private static OrderPlacedEvent BuildOrderPlacedEvent(DomainOrder order) =>
        new()
        {
            EventId = Guid.NewGuid(),
            EventType = EventTypes.OrderPlaced,
            OccurredAt = DateTimeOffset.UtcNow,
            CorrelationId = order.OrderId.ToString(),
            OrderId = order.OrderId,
            Customer = new CustomerInfo { CustomerId = order.CustomerId },
            TotalAmount = order.TotalAmount,
            Currency = order.Currency,
            PlacedAt = order.PlacedAt,
            Items = order.Lines.Select(l => new OrderItem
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