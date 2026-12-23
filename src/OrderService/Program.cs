using CommerceHub.AspNetCore;
using CommerceHub.AspNetCore.Observability;
using CommerceHub.AspNetCore.Security;
using OrderService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.AddCommerceHubObservability("OrderService");
builder.Services.AddCommerceHubAuthentication(builder.Configuration);
builder.Services.AddCommerceHubServiceHttpClients();
builder.Services.AddCommerceHubExceptionHandling();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Order Service API", Version = "v1" });
});

builder.Services.AddServiceDependencies(builder.Configuration);

var app = builder.Build();

app.UseCommerceHubObservability();
app.UseCommerceHubExceptionHandling();
app.UseCommerceHubAuthentication();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Order Service API v1"));
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();