using System.Net;
using System.Net.Http.Json;
using CommerceHub.ServiceTests.Common;
using ProductDetailsService.DTOs;

namespace CommerceHub.ServiceTests.ProductDetailsService;

public sealed class ProductDetailsApiTests : IClassFixture<TestWebApplicationFactory<global::ProductDetailsService.Program>>
{
    private readonly TestWebApplicationFactory<global::ProductDetailsService.Program> _factory;

    public ProductDetailsApiTests(TestWebApplicationFactory<global::ProductDetailsService.Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Create_Get_And_Delete_ProductDetails()
    {
        var productId = Guid.NewGuid();
        using var client = _factory.CreateClient().WithBearer(TestJwt.CreateAdminToken());

        var create = await client.PostJsonAsync("/api/product-details", new CreateProductDetailsRequest
        {
            ProductId = productId,
            Size = "L",
            Design = "Striped",
            Description = "Test details",
            UnitPrice = 19.5m,
            Currency = "USD",
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        client.WithBearer(TestJwt.CreateCustomerToken(Guid.NewGuid()));
        var dto = await client.GetFromJsonAsync<ProductDetailsDto>($"/api/product-details/{productId}");
        Assert.NotNull(dto);
        Assert.Equal("L", dto!.Size);

        client.WithBearer(TestJwt.CreateAdminToken());
        var delete = await client.DeleteAsync($"/api/product-details/{productId}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
    }

    [Fact]
    public async Task Create_With_Invalid_ProductId_Returns_BadRequest()
    {
        using var client = _factory.CreateClient().WithBearer(TestJwt.CreateAdminToken());

        var response = await client.PostJsonAsync("/api/product-details", new CreateProductDetailsRequest
        {
            ProductId = Guid.Empty,
            Size = "S",
            Design = "X",
            UnitPrice = 1m,
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}