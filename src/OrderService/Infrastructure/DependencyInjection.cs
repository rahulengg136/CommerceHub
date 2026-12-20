namespace OrderService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services)
    {
        services.AddScoped<Interfaces.IOrderService, Services.OrderManager>();
        return services;
    }
}
