namespace InventoryService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services)
    {
        services.AddScoped<Interfaces.IInventoryService, Services.InventoryManager>();
        return services;
    }
}
