using System.Net;
using System.Net.Http.Json;
using CommerceHub.ServiceTests.Common;
using InventoryService.DTOs;
using Microsoft.Extensions.DependencyInjection;
using ProductDetailsService.DTOs;
using ProductService.DTOs;
using ProductService.Infrastructure;
using ProductService.Infrastructure.Clients;

namespace CommerceHub.ServiceTests.ProductService;

public sealed class ProductDownstreamIntegrationTests : IAsyncLifetime
{
    private TestWebApplicationFactory<global::ProductDetailsService.Program> _detailsFactory = null!;
    private TestWebApplicationFactory<global::InventoryService.Program> _inventoryFactory = null!;
    private TestWebApplicationFactory<global::ProductService.Program> _productFactory = null!;

    public Task InitializeAsync()
    {
        _detailsFactory = new TestWebApplicationFactory<global::ProductDetailsService.Program>();
        _inventoryFactory = new TestWebApplicationFactory<global::InventoryService.Program>();
        _productFactory = new TestWebApplicationFactory<global::ProductService.Program>();

        _productFactory.ConfigureTestServices(services =>
        {
            services.AddHttpClient(HttpClientNames.ProductDetailsService)
                .ConfigurePrimaryHttpMessageHandler(_ => _detailsFactory.Server.CreateHandler())
                .ConfigureHttpClient(c => c.BaseAddress = new Uri("http://localhost"));

            services.AddHttpClient(HttpClientNames.InventoryService)
                .ConfigurePrimaryHttpMessageHandler(_ => _inventoryFactory.Server.CreateHandler())
                .ConfigureHttpClient(c => c.BaseAddress = new Uri("http://localhost"));
        });

        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        _productFactory.Dispose();
        _inventoryFactory.Dispose();
        _detailsFactory.Dispose();
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Product_GetById_Enriches_Details_And_Inventory_From_Dependencies()
    {
        var adminToken = TestJwt.CreateAdminToken();
        using var detailsClient = _detailsFactory.CreateClient().WithBearer(adminToken);
        using var inventoryClient = _inventoryFactory.CreateClient().WithBearer(adminToken);
        using var productClient = _productFactory.CreateClient().WithBearer(adminToken);

        var created = await productClient.PostJsonAsync("/api/products", new CreateProductRequest
        {
            Name = "Enriched Product",
            Category = "Integration",
        });
        var product = await created.Content.ReadFromJsonAsync<ProductResponse>();
        Assert.NotNull(product);

        var detailsResponse = await detailsClient.PostJsonAsync("/api/product-details", new CreateProductDetailsRequest
        {
            ProductId = product!.ProductId,
            Size = "M",
            Design = "Test",
            UnitPrice = 49.99m,
            Currency = "USD",
        });
        Assert.Equal(HttpStatusCode.Created, detailsResponse.StatusCode);

        var inventoryResponse = await inventoryClient.PostJsonAsync("/api/inventory", new AddInventoryRequest
        {
            ProductId = product.ProductId,
            Quantity = 25,
        });
        Assert.Equal(HttpStatusCode.Created, inventoryResponse.StatusCode);

        productClient.WithBearer(TestJwt.CreateCustomerToken(Guid.NewGuid()));
        var enriched = await productClient.GetFromJsonAsync<ProductResponse>($"/api/products/{product.ProductId}");
        Assert.NotNull(enriched);
        Assert.Equal(49.99m, enriched!.Details?.UnitPrice);
        Assert.Equal(25, enriched.Stock?.QuantityAvailable);
    }
}