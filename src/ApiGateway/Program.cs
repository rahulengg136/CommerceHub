using ApiGateway.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddReverseProxy()
    .LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "CommerceHub API Gateway", Version = "v1" });
});

builder.Services.AddGatewayServices();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "CommerceHub API Gateway v1"));
}

app.UseHttpsRedirection();
app.MapControllers();
app.MapReverseProxy();

app.Run();