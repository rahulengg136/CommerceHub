using System.Net;
using System.Net.Http.Json;
using CommerceHub.ServiceTests.Common;
using ProductService.DTOs;

namespace CommerceHub.ServiceTests.ProductService;

public sealed class ProductsApiTests : IClassFixture<TestWebApplicationFactory<global::ProductService.Program>>
{
    private readonly TestWebApplicationFactory<global::ProductService.Program> _factory;
    private readonly Guid _customerId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    public ProductsApiTests(TestWebApplicationFactory<global::ProductService.Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Create_And_Delete_Product_As_Admin()
    {
        using var client = _factory.CreateClient().WithBearer(TestJwt.CreateAdminToken());

        var createResponse = await client.PostJsonAsync("/api/products", new CreateProductRequest
        {
            Name = "Unit Test Shoe",
            Category = "Tests",
            Summary = "Created by xUnit",
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<ProductResponse>();
        Assert.NotNull(created);

        var deleteResponse = await client.DeleteAsync($"/api/products/{created!.ProductId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getResponse = await client.GetAsync($"/api/products/{created.ProductId}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task List_Products_Supports_Pagination()
    {
        using var client = _factory.CreateClient().WithBearer(TestJwt.CreateAdminToken());

        for (var i = 0; i < 3; i++)
        {
            await client.PostJsonAsync("/api/products", new CreateProductRequest
            {
                Name = $"Paged Product {i}",
                Category = "Tests",
            });
        }

        client.WithBearer(TestJwt.CreateCustomerToken(_customerId));
        var page = await client.GetFromJsonAsync<PaginatedProductsResponse>("/api/products?page=1&pageSize=2");
        Assert.NotNull(page);
        Assert.Equal(1, page!.Page);
        Assert.Equal(2, page.PageSize);
        Assert.True(page.Items.Count <= 2);
        Assert.True(page.TotalCount >= 3);
    }

    [Fact]
    public async Task Create_Product_With_Invalid_Input_Returns_BadRequest()
    {
        using var client = _factory.CreateClient().WithBearer(TestJwt.CreateAdminToken());

        var response = await client.PostJsonAsync("/api/products", new CreateProductRequest
        {
            Name = "",
            Category = "",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Create_Product_Without_Token_Returns_Unauthorized()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostJsonAsync("/api/products", new CreateProductRequest
        {
            Name = "No Auth",
            Category = "Tests",
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Create_Product_As_Customer_Returns_Forbidden()
    {
        using var client = _factory.CreateClient()
            .WithBearer(TestJwt.CreateCustomerToken(_customerId));

        var response = await client.PostJsonAsync("/api/products", new CreateProductRequest
        {
            Name = "Forbidden",
            Category = "Tests",
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}