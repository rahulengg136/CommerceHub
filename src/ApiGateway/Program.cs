using ApiGateway.Infrastructure;
using ApiGateway.Middleware;
using CommerceHub.AspNetCore;
using CommerceHub.AspNetCore.Observability;
using CommerceHub.AspNetCore.Security;

var builder = WebApplication.CreateBuilder(args);

builder.AddCommerceHubObservability("ApiGateway");
builder.Services.AddCommerceHubAuthentication(builder.Configuration);
builder.Services.AddCommerceHubReverseProxy(builder.Configuration);
builder.Services.AddCommerceHubExceptionHandling();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "CommerceHub API Gateway", Version = "v1" });
});

builder.Services.AddGatewayServices();

var app = builder.Build();

app.UseCommerceHubObservability();
app.UseCommerceHubExceptionHandling();
app.UseCommerceHubAuthentication();
app.UseMiddleware<GatewayApiAuthorizationMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "CommerceHub API Gateway v1"));
}
else
{
    app.UseHttpsRedirection();
}

app.UseMiddleware<ForwarderErrorHandlingMiddleware>();

app.MapControllers();
app.MapReverseProxy();

app.Run();