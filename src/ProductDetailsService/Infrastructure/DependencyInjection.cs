using ProductDetailsService.Interfaces;
using ProductDetailsService.Services;

namespace ProductDetailsService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services)
    {
        services.AddSingleton<IProductDetailsStore, InMemoryProductDetailsStore>();
        services.AddScoped<IProductDetailsService, ProductDetailsManager>();
        return services;
    }
}