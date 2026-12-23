using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace CommerceHub.ServiceTests.Common;

public class TestWebApplicationFactory<TEntryPoint> : WebApplicationFactory<TEntryPoint>
    where TEntryPoint : class
{
    private Action<IServiceCollection>? _configureTestServices;

    public void ConfigureTestServices(Action<IServiceCollection> configure)
    {
        _configureTestServices = configure;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Development);

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:Jwt:Issuer"] = TestJwt.Issuer,
                ["Authentication:Jwt:Audience"] = TestJwt.Audience,
                ["Authentication:Jwt:SigningKey"] = TestJwt.SigningKey,
                ["RabbitMQ:Enabled"] = "false",
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IHostedService>();
            _configureTestServices?.Invoke(services);
        });
    }
}