using System.Net;
using System.Net.Http.Json;
using CommerceHub.ServiceTests.Common;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrderService.Checkout;
using OrderService.DTOs;

namespace CommerceHub.ServiceTests.OrderService;

public sealed class OrdersApiTests
{
    private static readonly Guid CustomerId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Fact]
    public async Task Checkout_Returns_401_Without_Token()
    {
        using var factory = new TestWebApplicationFactory<global::OrderService.Program>();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync($"/api/orders/{CustomerId}/checkout", new CheckoutRequest());
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Checkout_Returns_403_For_Other_Customer()
    {
        using var factory = new TestWebApplicationFactory<global::OrderService.Program>();
        using var client = factory.CreateClient();
        client.WithBearer(TestJwt.CreateCustomerToken(Guid.NewGuid()));

        var response = await client.PostAsJsonAsync($"/api/orders/{CustomerId}/checkout", new CheckoutRequest());
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Checkout_Returns_201_When_Orchestrator_Succeeds()
    {
        var orderId = Guid.NewGuid();
        using var factory = new TestWebApplicationFactory<global::OrderService.Program>();
        factory.ConfigureTestServices(services =>
        {
            services.RemoveAll<ICheckoutOrchestrator>();
            services.AddSingleton<ICheckoutOrchestrator>(new StubCheckoutOrchestrator(orderId));
        });

        using var client = factory.CreateClient();
        client.WithBearer(TestJwt.CreateCustomerToken(CustomerId));

        var response = await client.PostAsJsonAsync($"/api/orders/{CustomerId}/checkout", new CheckoutRequest());
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(body);
        Assert.Equal(orderId, body!.OrderId);
    }

    private sealed class StubCheckoutOrchestrator(Guid orderId) : ICheckoutOrchestrator
    {
        public Task<CheckoutResult> CheckoutAsync(Guid customerId, CancellationToken cancellationToken = default) =>
            Task.FromResult(CheckoutResult.Ok(new OrderResponse
            {
                OrderId = orderId,
                CustomerId = customerId,
                TotalAmount = 20m,
                Currency = "USD",
                Status = "Placed",
            }));
    }
}