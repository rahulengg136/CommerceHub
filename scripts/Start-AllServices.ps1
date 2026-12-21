# Starts CommerceHub microservices + DevPortal (http launch profile).
$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

$projects = @(
    @{ Name = "DevPortal";             Path = "src/DevPortal";             Port = 5058 },
    @{ Name = "ApiGateway";              Path = "src/ApiGateway";              Port = 5277 },
    @{ Name = "ProductService";          Path = "src/ProductService";          Port = 5043 },
    @{ Name = "ProductDetailsService";   Path = "src/ProductDetailsService";   Port = 5095 },
    @{ Name = "InventoryService";        Path = "src/InventoryService";        Port = 5222 },
    @{ Name = "CartService";             Path = "src/CartService";             Port = 5086 },
    @{ Name = "OrderService";            Path = "src/OrderService";            Port = 5191 },
    @{ Name = "NotificationService";     Path = "src/NotificationService";     Port = 5065 }
)

Write-Host "Building solution..."
dotnet build (Join-Path $root "EcommerceMicroservices.sln") -v q
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

foreach ($p in $projects) {
    $projDir = Join-Path $root $p.Path
    Write-Host "Starting $($p.Name) on port $($p.Port)..."
    Start-Process -FilePath "dotnet" -ArgumentList "run", "--launch-profile", "http", "--no-build" `
        -WorkingDirectory $projDir -WindowStyle Minimized
}

Write-Host ""
Write-Host "Dev Portal: http://localhost:5058"
Write-Host "Allow a few seconds for all services to start."