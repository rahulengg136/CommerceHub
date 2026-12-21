using CommerceHub.Messaging.Abstractions;
using CommerceHub.Messaging.Configuration;
using CommerceHub.Messaging.Consuming;
using CommerceHub.Messaging.Infrastructure;
using CommerceHub.Messaging.Publishing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CommerceHub.Messaging;

public static class DependencyInjection
{
    public static IServiceCollection AddCommerceHubRabbitMq(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<RabbitMqOptions>(configuration.GetSection(RabbitMqOptions.SectionName));

        services.TryAddSingleton<RabbitMqConnectionManager>();
        services.TryAddSingleton<RabbitMqTopologyBootstrapper>();

        services.AddSingleton<IEventPublisher>(sp =>
        {
            var options = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<RabbitMqOptions>>().Value;
            return options.Enabled
                ? sp.GetRequiredService<RabbitMqEventPublisher>()
                : sp.GetRequiredService<LoggingEventPublisher>();
        });

        services.TryAddSingleton<RabbitMqEventPublisher>();
        services.TryAddSingleton<LoggingEventPublisher>();

        return services;
    }

    public static IServiceCollection AddRabbitMqEventConsumer<TEvent, THandler, TOptions>(
        this IServiceCollection services,
        IConfigurationSection? consumerSection = null,
        Action<TOptions>? configure = null)
        where TEvent : class
        where THandler : class, IEventHandler<TEvent>
        where TOptions : EventConsumerOptions, new()
    {
        services.AddScoped<IEventHandler<TEvent>, THandler>();

        if (consumerSection is not null)
        {
            services.Configure<TOptions>(consumerSection);
        }

        if (configure is not null)
        {
            services.Configure(configure);
        }

        services.AddHostedService<RabbitMqEventConsumerHostedService<TEvent, TOptions>>();
        return services;
    }
}