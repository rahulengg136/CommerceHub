# Verifies Docker Compose DNS-based HTTP reachability between services (run after stack is healthy).
$ErrorActionPreference = "Stop"

function Assert-CurlFromService {
    param(
        [string] $FromService,
        [string] $Url,
        [string] $Description
    )

    Write-Host "  $Description ..."
    docker compose exec -T $FromService curl -sf $Url | Out-Null
    if ($LASTEXITCODE -ne 0) {
        throw "Failed: $FromService -> $Url"
    }
}

Push-Location (Split-Path -Parent $PSScriptRoot)
try {
    Write-Host "Checking Compose DNS HTTP connectivity inside containers..."
    Assert-CurlFromService -FromService "product-service" -Url "http://product-details-service:8080/api/health" -Description "Product -> Product Details"
    Assert-CurlFromService -FromService "product-service" -Url "http://inventory-service:8080/api/health" -Description "Product -> Inventory"
    Assert-CurlFromService -FromService "cart-service" -Url "http://product-service:8080/api/health" -Description "Cart -> Product"
    Assert-CurlFromService -FromService "order-service" -Url "http://cart-service:8080/api/health" -Description "Order -> Cart"
    Assert-CurlFromService -FromService "order-service" -Url "http://inventory-service:8080/api/health" -Description "Order -> Inventory"
    Assert-CurlFromService -FromService "order-service" -Url "http://product-service:8080/api/health" -Description "Order -> Product"
    Assert-CurlFromService -FromService "api-gateway" -Url "http://product-service:8080/api/health" -Description "Gateway cluster DNS -> Product"
    Write-Host "All service-discovery connectivity checks passed."
}
finally {
    Pop-Location
}