namespace CartService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services)
    {
        services.AddScoped<Interfaces.ICartService, Services.CartManager>();
        return services;
    }
}
