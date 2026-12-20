# Generates shared folder layout for CommerceHub microservice projects.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

$services = @(
    @{
        Project = 'ProductService'
        ServiceTitle = 'Product Service'
        Interface = 'IProductCatalogService'
        Implementation = 'ProductCatalogService'
        Model = 'Product'
        Dto = 'ProductDto'
    },
    @{
        Project = 'ProductDetailsService'
        ServiceTitle = 'Product Details Service'
        Interface = 'IProductDetailsService'
        Implementation = 'ProductDetailsService'
        Model = 'ProductDetail'
        Dto = 'ProductDetailDto'
    },
    @{
        Project = 'InventoryService'
        ServiceTitle = 'Inventory Service'
        Interface = 'IInventoryService'
        Implementation = 'InventoryManager'
        Model = 'InventoryItem'
        Dto = 'InventoryItemDto'
    },
    @{
        Project = 'CartService'
        ServiceTitle = 'Cart Service'
        Interface = 'ICartService'
        Implementation = 'CartManager'
        Model = 'Cart'
        Dto = 'CartDto'
    },
    @{
        Project = 'OrderService'
        ServiceTitle = 'Order Service'
        Interface = 'IOrderService'
        Implementation = 'OrderManager'
        Model = 'Order'
        Dto = 'OrderDto'
    },
    @{
        Project = 'NotificationService'
        ServiceTitle = 'Notification Service'
        Interface = 'INotificationService'
        Implementation = 'NotificationProcessor'
        Model = 'NotificationMessage'
        Dto = 'NotificationDto'
    }
)

foreach ($svc in $services) {
    $project = $svc.Project
    $basePath = Join-Path $root "src/$project"

    $programCs = @"
using $project.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new() { Title = "$($svc.ServiceTitle) API", Version = "v1" });
});

builder.Services.AddServiceDependencies();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/swagger/v1/swagger.json", "$($svc.ServiceTitle) API v1"));
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
"@
    Set-Content -Path (Join-Path $basePath 'Program.cs') -Value $programCs -Encoding utf8

    $di = @"
namespace $project.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddServiceDependencies(this IServiceCollection services)
    {
        services.AddScoped<$project.Interfaces.$($svc.Interface), $project.Services.$($svc.Implementation)>();
        return services;
    }
}
"@
    New-Item -ItemType Directory -Force -Path (Join-Path $basePath 'Infrastructure') | Out-Null
    Set-Content -Path (Join-Path $basePath 'Infrastructure/DependencyInjection.cs') -Value $di -Encoding utf8

    $iface = @"
namespace $project.Interfaces;

/// <summary>
/// Application service contract for $($svc.ServiceTitle.ToLowerInvariant()).
/// </summary>
public interface $($svc.Interface)
{
}
"@
    New-Item -ItemType Directory -Force -Path (Join-Path $basePath 'Interfaces') | Out-Null
    Set-Content -Path (Join-Path $basePath "Interfaces/$($svc.Interface).cs") -Value $iface -Encoding utf8

    $impl = @"
namespace $project.Services;

/// <summary>
/// Placeholder implementation; business logic will be added in a later iteration.
/// </summary>
public sealed class $($svc.Implementation) : Interfaces.$($svc.Interface)
{
}
"@
    New-Item -ItemType Directory -Force -Path (Join-Path $basePath 'Services') | Out-Null
    Set-Content -Path (Join-Path $basePath "Services/$($svc.Implementation).cs") -Value $impl -Encoding utf8

    $model = @"
namespace $project.Models;

/// <summary>
/// Domain model placeholder for $($svc.Model).
/// </summary>
public sealed class $($svc.Model)
{
    public Guid Id { get; set; }
}
"@
    New-Item -ItemType Directory -Force -Path (Join-Path $basePath 'Models') | Out-Null
    Set-Content -Path (Join-Path $basePath "Models/$($svc.Model).cs") -Value $model -Encoding utf8

    $dto = @"
namespace $project.DTOs;

/// <summary>
/// API contract placeholder for $($svc.Dto).
/// </summary>
public sealed class $($svc.Dto)
{
    public Guid Id { get; set; }
}
"@
    New-Item -ItemType Directory -Force -Path (Join-Path $basePath 'DTOs') | Out-Null
    Set-Content -Path (Join-Path $basePath "DTOs/$($svc.Dto).cs") -Value $dto -Encoding utf8

    $health = @"
using Microsoft.AspNetCore.Mvc;

namespace $project.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class HealthController : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult Get() =>
        Ok(new { status = "Healthy", service = "$project" });
}
"@
    New-Item -ItemType Directory -Force -Path (Join-Path $basePath 'Controllers') | Out-Null
    Set-Content -Path (Join-Path $basePath 'Controllers/HealthController.cs') -Value $health -Encoding utf8
}

Write-Host 'Service scaffolding complete.'