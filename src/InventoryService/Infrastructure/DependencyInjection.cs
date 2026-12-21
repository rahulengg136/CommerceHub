using InventoryService.Interfaces;
using InventoryService.Services;

namespace InventoryService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services)
    {
        services.AddSingleton<IInventoryStore, InMemoryInventoryStore>();
        services.AddScoped<IInventoryService, InventoryManager>();
        return services;
    }
}