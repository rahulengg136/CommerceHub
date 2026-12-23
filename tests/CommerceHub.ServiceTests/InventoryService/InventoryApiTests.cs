using System.Net;
using System.Net.Http.Json;
using CommerceHub.ServiceTests.Common;
using InventoryService.DTOs;

namespace CommerceHub.ServiceTests.InventoryService;

public sealed class InventoryApiTests : IClassFixture<TestWebApplicationFactory<global::InventoryService.Program>>
{
    private readonly TestWebApplicationFactory<global::InventoryService.Program> _factory;

    public InventoryApiTests(TestWebApplicationFactory<global::InventoryService.Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Add_Update_And_Reduce_Inventory()
    {
        var productId = Guid.NewGuid();
        using var client = _factory.CreateClient().WithBearer(TestJwt.CreateAdminToken());

        var add = await client.PostJsonAsync("/api/inventory", new AddInventoryRequest
        {
            ProductId = productId,
            Quantity = 10,
        });
        Assert.Equal(HttpStatusCode.Created, add.StatusCode);

        var update = await client.PutAsJsonAsync($"/api/inventory/{productId}", new UpdateInventoryRequest { Quantity = 8 });
        Assert.Equal(HttpStatusCode.OK, update.StatusCode);

        var reduce = await client.PostAsJsonAsync($"/api/inventory/{productId}/reduce", new ReduceInventoryRequest { Quantity = 3 });
        Assert.Equal(HttpStatusCode.OK, reduce.StatusCode);

        client.WithBearer(TestJwt.CreateCustomerToken(Guid.NewGuid()));
        var item = await client.GetFromJsonAsync<InventoryDto>($"/api/inventory/{productId}");
        Assert.NotNull(item);
        Assert.Equal(5, item!.QuantityAvailable);
    }

    [Fact]
    public async Task Reduce_Below_Zero_Returns_Conflict()
    {
        var productId = Guid.NewGuid();
        using var client = _factory.CreateClient().WithBearer(TestJwt.CreateAdminToken());

        await client.PostJsonAsync("/api/inventory", new AddInventoryRequest { ProductId = productId, Quantity = 2 });
        var reduce = await client.PostAsJsonAsync($"/api/inventory/{productId}/reduce", new ReduceInventoryRequest { Quantity = 10 });

        Assert.Equal(HttpStatusCode.Conflict, reduce.StatusCode);
    }
}