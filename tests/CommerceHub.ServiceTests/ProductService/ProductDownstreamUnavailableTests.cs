using System.Net;
using System.Net.Http.Json;
using CommerceHub.ServiceTests.Common;
using Microsoft.Extensions.DependencyInjection;
using ProductService.DTOs;
using ProductService.Infrastructure;
using ProductService.Infrastructure.Clients;

namespace CommerceHub.ServiceTests.ProductService;

public sealed class ProductDownstreamUnavailableTests
{
    [Fact]
    public async Task Product_GetById_Marks_Details_Unavailable_When_Downstream_Returns_503()
    {
        using var factory = new TestWebApplicationFactory<global::ProductService.Program>();
        factory.ConfigureTestServices(services =>
        {
            services.AddHttpClient(HttpClientNames.ProductDetailsService)
                .ConfigurePrimaryHttpMessageHandler(() => new FixedStatusHandler(HttpStatusCode.ServiceUnavailable))
                .ConfigureHttpClient(c => c.BaseAddress = new Uri("http://localhost"));

            services.AddHttpClient(HttpClientNames.InventoryService)
                .ConfigurePrimaryHttpMessageHandler(() => new FixedStatusHandler(HttpStatusCode.ServiceUnavailable))
                .ConfigureHttpClient(c => c.BaseAddress = new Uri("http://localhost"));
        });

        using var client = factory.CreateClient();
        client.WithBearer(TestJwt.CreateAdminToken());

        var created = await client.PostJsonAsync("/api/products", new CreateProductRequest
        {
            Name = "Downstream Down",
            Category = "Test",
        });
        var product = await created.Content.ReadFromJsonAsync<ProductResponse>();
        Assert.NotNull(product);

        client.WithBearer(TestJwt.CreateCustomerToken(Guid.NewGuid()));
        var enriched = await client.GetFromJsonAsync<ProductResponse>($"/api/products/{product!.ProductId}");
        Assert.NotNull(enriched);
        Assert.NotNull(enriched!.Details);
        Assert.Equal(DownstreamFetchStatus.Unavailable, enriched.Details!.FetchStatus);
        Assert.NotNull(enriched.Stock);
        Assert.Equal(DownstreamFetchStatus.Unavailable, enriched.Stock!.FetchStatus);
    }

    private sealed class FixedStatusHandler(HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status));
    }
}