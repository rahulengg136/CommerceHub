namespace ProductDetailsService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services)
    {
        services.AddScoped<Interfaces.IProductDetailsService, Services.ProductDetailsService>();
        return services;
    }
}
