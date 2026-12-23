using CommerceHub.Contracts.Events;
using CommerceHub.ServiceTests.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using OrderService.Checkout;
using OrderService.Infrastructure;
using OrderService.Infrastructure.Clients;
using OrderService.Infrastructure.Messaging;
using OrderService.Interfaces;

namespace CommerceHub.ServiceTests.OrderService;

public sealed class CheckoutOrchestratorTests
{
  private readonly Guid _customerId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
  private readonly Guid _productId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public async Task Checkout_Fails_When_Cart_Is_Empty()
    {
        var orchestrator = BuildOrchestrator(
            cart: new StubCartClient
            {
                Cart = new CartSnapshot { CustomerId = _customerId, Items = [] },
            },
            inventory: new StubInventoryClient(),
            catalog: new StubProductCatalogClient { IsValid = true },
            publisher: new CapturingEventPublisher());

        var result = await orchestrator.CheckoutAsync(_customerId);
        Assert.False(result.Success);
        Assert.Equal(StatusCodes.Status400BadRequest, result.StatusCode);
    }

    [Fact]
    public async Task Checkout_Fails_When_Product_Validation_Fails()
    {
        var orchestrator = BuildOrchestrator(
            cart: new StubCartClient
            {
                Cart = new CartSnapshot
                {
                    CustomerId = _customerId,
                    Items =
                    [
                        new CartLineSnapshot
                        {
                            ProductId = _productId,
                            ProductName = "Widget",
                            Quantity = 1,
                            UnitPrice = 10m,
                            LineSubtotal = 10m,
                            Currency = "USD",
                        },
                    ],
                },
            },
            inventory: new StubInventoryClient { Available = 10 },
            catalog: new StubProductCatalogClient { IsValid = false, NotFound = true },
            publisher: new CapturingEventPublisher());

        var result = await orchestrator.CheckoutAsync(_customerId);
        Assert.False(result.Success);
        Assert.Equal(StatusCodes.Status404NotFound, result.StatusCode);
    }

    [Fact]
    public async Task Checkout_Fails_When_Cart_Service_Unavailable()
    {
        var orchestrator = BuildOrchestrator(
            cart: new StubCartClient { Cart = null },
            inventory: new StubInventoryClient(),
            catalog: new StubProductCatalogClient(),
            publisher: new CapturingEventPublisher());

        var result = await orchestrator.CheckoutAsync(_customerId);
        Assert.False(result.Success);
        Assert.Equal(StatusCodes.Status502BadGateway, result.StatusCode);
    }

    [Fact]
    public async Task Checkout_Fails_When_Inventory_Is_Insufficient()
    {
        var orchestrator = BuildOrchestrator(
            cart: new StubCartClient
            {
                Cart = new CartSnapshot
                {
                    CustomerId = _customerId,
                    Items =
                    [
                        new CartLineSnapshot
                        {
                            ProductId = _productId,
                            ProductName = "Widget",
                            Quantity = 5,
                            UnitPrice = 10m,
                            LineSubtotal = 50m,
                            Currency = "USD",
                        },
                    ],
                },
            },
            inventory: new StubInventoryClient { Available = 1 },
            catalog: new StubProductCatalogClient { IsValid = true },
            publisher: new CapturingEventPublisher());

        var result = await orchestrator.CheckoutAsync(_customerId);
        Assert.False(result.Success);
        Assert.Equal(StatusCodes.Status409Conflict, result.StatusCode);
    }

    [Fact]
    public async Task Checkout_Succeeds_And_Publishes_OrderPlaced_Event()
    {
        var publisher = new CapturingEventPublisher();
        var orchestrator = BuildOrchestrator(
            cart: new StubCartClient
            {
                Cart = new CartSnapshot
                {
                    CustomerId = _customerId,
                    Items =
                    [
                        new CartLineSnapshot
                        {
                            ProductId = _productId,
                            ProductName = "Widget",
                            Quantity = 2,
                            UnitPrice = 10m,
                            LineSubtotal = 20m,
                            Currency = "USD",
                        },
                    ],
                },
            },
            inventory: new StubInventoryClient { Available = 10 },
            catalog: new StubProductCatalogClient { IsValid = true },
            publisher: publisher);

        var result = await orchestrator.CheckoutAsync(_customerId);

        Assert.True(result.Success);
        Assert.NotNull(result.Order);
        Assert.Single(publisher.Published);
        Assert.Equal(EventTypes.OrderPlaced, publisher.Published[0].RoutingKey);
        Assert.IsType<OrderPlacedEvent>(publisher.Published[0].Event);
    }

    private static CheckoutOrchestrator BuildOrchestrator(
        StubCartClient cart,
        StubInventoryClient inventory,
        StubProductCatalogClient catalog,
        CapturingEventPublisher publisher)
    {
        var orderStore = new InMemoryOrderStore();
        var eventPublisher = new OrderIntegrationEventPublisher(publisher);
        var compensator = new CheckoutCompensator(inventory, NullLogger<CheckoutCompensator>.Instance);

        return new CheckoutOrchestrator(
            cart,
            inventory,
            catalog,
            orderStore,
            eventPublisher,
            compensator,
            NullLogger<CheckoutOrchestrator>.Instance);
    }

    private sealed class StubCartClient : ICartServiceClient
    {
        public CartSnapshot? Cart { get; init; }

        public Task<CartSnapshot?> GetCartAsync(Guid customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(Cart);

        public Task<bool> ClearCartAsync(Guid customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(true);
    }

    private sealed class StubInventoryClient : IInventoryServiceClient
    {
        public int Available { get; init; } = 100;

        public Task<InventorySnapshot?> GetInventoryAsync(Guid productId, CancellationToken cancellationToken = default) =>
            Task.FromResult<InventorySnapshot?>(new InventorySnapshot { QuantityAvailable = Available });

        public Task<(bool Success, string? Error)> ReduceStockAsync(
            Guid productId,
            int quantity,
            CancellationToken cancellationToken = default)
        {
            if (Available < quantity)
            {
                return Task.FromResult<(bool, string?)>((false, "Insufficient stock."));
            }

            return Task.FromResult<(bool, string?)>((true, null));
        }

        public Task RestoreStockAsync(Guid productId, int quantity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;
    }

    private sealed class StubProductCatalogClient : IProductCatalogClient
    {
        public bool IsValid { get; init; } = true;

        public bool NotFound { get; init; }

        public Task<ProductValidationResult> ValidateProductAsync(Guid productId, CancellationToken cancellationToken = default) =>
            Task.FromResult(IsValid
                ? ProductValidationResult.Valid("Widget", "M", "Plain")
                : ProductValidationResult.Invalid("Product invalid", NotFound));
    }
}