using CommerceHub.AspNetCore;
using CommerceHub.AspNetCore.Observability;
using NotificationService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.AddCommerceHubObservability("NotificationService");
builder.Services.AddCommerceHubExceptionHandling();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "Notification Service API", Version = "v1" });
});

builder.Services.AddServiceDependencies(builder.Configuration);

var app = builder.Build();

app.UseCommerceHubObservability();
app.UseCommerceHubExceptionHandling();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "Notification Service API v1"));
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();