namespace ProductService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services)
    {
        services.AddScoped<Interfaces.IProductCatalogService, Services.ProductCatalogService>();
        return services;
    }
}
