using ApiGateway.Interfaces;
using ApiGateway.Services;

namespace ApiGateway.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddGatewayServices(this IServiceCollection services)
    {
        services.AddSingleton<IGatewayMetadataProvider, GatewayMetadataProvider>();
        return services;
    }
}