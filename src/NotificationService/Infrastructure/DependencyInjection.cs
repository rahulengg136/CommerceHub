namespace NotificationService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services)
    {
        services.AddScoped<Interfaces.INotificationService, Services.NotificationProcessor>();
        return services;
    }
}
