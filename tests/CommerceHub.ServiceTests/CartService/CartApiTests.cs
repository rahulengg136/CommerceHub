using System.Net;
using System.Net.Http.Json;
using CartService.DTOs;
using CartService.Interfaces;
using CommerceHub.ServiceTests.Common;
using Microsoft.Extensions.DependencyInjection;

namespace CommerceHub.ServiceTests.CartService;

public sealed class CartApiTests : IClassFixture<CartWebApplicationFactory>
{
    private readonly CartWebApplicationFactory _factory;
    private readonly Guid _customerId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
    private readonly Guid _otherCustomerId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid ProductId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    public CartApiTests(CartWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Add_Get_And_Remove_Cart_Items()
    {
        using var client = _factory.CreateClient()
            .WithBearer(TestJwt.CreateCustomerToken(_customerId));

        var add = await client.PostJsonAsync($"/api/cart/{_customerId}/items", new AddCartItemRequest
        {
            ProductId = ProductId,
            Quantity = 2,
        });
        Assert.Equal(HttpStatusCode.OK, add.StatusCode);

        var cart = await client.GetFromJsonAsync<CartResponse>($"/api/cart/{_customerId}");
        Assert.NotNull(cart);
        Assert.Single(cart!.Items);

        var remove = await client.DeleteAsync($"/api/cart/{_customerId}/items/{ProductId}");
        Assert.Equal(HttpStatusCode.OK, remove.StatusCode);

        var cleared = await client.GetFromJsonAsync<CartResponse>($"/api/cart/{_customerId}");
        Assert.NotNull(cleared);
        Assert.Empty(cleared!.Items);
    }

    [Fact]
    public async Task Cart_Access_With_Different_Customer_Returns_Forbidden()
    {
        using var client = _factory.CreateClient()
            .WithBearer(TestJwt.CreateCustomerToken(_customerId));

        var response = await client.GetAsync($"/api/cart/{_otherCustomerId}");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}

public sealed class CartWebApplicationFactory : TestWebApplicationFactory<global::CartService.Program>
{
    public CartWebApplicationFactory()
    {
        ConfigureTestServices(services =>
        {
            services.AddSingleton<IProductCatalogClient>(new StubProductCatalogClient());
        });
    }

    private sealed class StubProductCatalogClient : IProductCatalogClient
    {
        public Task<ProductPriceResult> GetProductPriceAsync(Guid productId, CancellationToken cancellationToken = default) =>
            Task.FromResult(ProductPriceResult.Found("Test Product", 25m, "USD"));
    }
}