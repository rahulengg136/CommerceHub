# Saves API demo artifacts under docs/screenshots/ (JSON + simple PNG captions).
# For live UI captures (Docker Desktop, RabbitMQ UI, Postman), run this after Run-AssignmentDemo.ps1
# and take manual screenshots using docs/screenshots/CAPTURE_CHECKLIST.md.

param(
    [string] $BaseUrl = "http://localhost:5277",
    [string] $OutputDir = "",
    [Guid] $CustomerId = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutputDir)) {
    $OutputDir = Join-Path $root "docs\screenshots"
}
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

function Save-TextPng {
    param([string] $Title, [string] $Body, [string] $FileName)
    Add-Type -AssemblyName System.Drawing
    $fontTitle = New-Object System.Drawing.Font("Segoe UI", 14, [System.Drawing.FontStyle]::Bold)
    $fontBody = New-Object System.Drawing.Font("Consolas", 10)
    $padding = 20
    $maxWidth = 1100
  $lines = ($Body -split "`n")
    $lineHeight = 18
    $height = [Math]::Min(1600, $padding * 2 + 40 + ($lines.Count * $lineHeight))
    $bmp = New-Object System.Drawing.Bitmap $maxWidth, $height
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.Clear([System.Drawing.Color]::FromArgb(248, 249, 252))
    $g.DrawString($Title, $fontTitle, [System.Drawing.Brushes]::DarkSlateGray, $padding, $padding)
    $y = $padding + 36
    foreach ($line in $lines) {
        $g.DrawString($line, $fontBody, [System.Drawing.Brushes]::Black, $padding, $y)
        $y += $lineHeight
        if ($y -gt ($height - $padding)) { break }
    }
    $path = Join-Path $OutputDir $FileName
    $bmp.Save($path, [System.Drawing.Imaging.ImageFormat]::Png)
    $g.Dispose(); $bmp.Dispose()
    Write-Host "Wrote $path"
}

$demoScript = Join-Path $PSScriptRoot "Run-AssignmentDemo.ps1"
$logFile = Join-Path $OutputDir "demo-transcript.txt"
& $demoScript -BaseUrl $BaseUrl -CustomerId $CustomerId *>&1 | Tee-Object -FilePath $logFile

# Re-run key calls for structured JSON artifacts
function Get-DevToken {
    param([string] $Role, [Guid] $CustId = [Guid]::Empty)
    $body = @{ subject = "screenshot"; role = $Role }
    if ($CustId -ne [Guid]::Empty) { $body.customerId = $CustId.ToString() }
    (Invoke-RestMethod -Uri "$BaseUrl/api/auth/token" -Method Post -Body ($body | ConvertTo-Json) -ContentType "application/json").accessToken
}
$admin = Get-DevToken Admin $null
$customer = Get-DevToken Customer $CustomerId
$hA = @{ Authorization = "Bearer $admin" }
$hC = @{ Authorization = "Bearer $customer" }

$p = Invoke-RestMethod "$BaseUrl/api/products" -Method Post -Headers $hA `
    -Body '{"name":"Screenshot Product","category":"Demo","summary":"Evidence"}' -ContentType "application/json"
$p | ConvertTo-Json -Depth 5 | Set-Content (Join-Path $OutputDir "01-product-create.json") -Encoding UTF8

$list = Invoke-RestMethod "$BaseUrl/api/products?page=1&pageSize=5" -Headers $hC
$list | ConvertTo-Json -Depth 6 | Set-Content (Join-Path $OutputDir "02-product-listing.json") -Encoding UTF8

Invoke-RestMethod "$BaseUrl/api/product-details" -Method Post -Headers $hA `
    -Body (@{ productId = $p.productId; size = "M"; design = "X"; unitPrice = 29.5; currency = "USD" } | ConvertTo-Json) `
    -ContentType "application/json" | Out-Null
Invoke-RestMethod "$BaseUrl/api/inventory" -Method Post -Headers $hA `
    -Body (@{ productId = $p.productId; quantity = 20 } | ConvertTo-Json) -ContentType "application/json" | Out-Null

$cart = Invoke-RestMethod "$BaseUrl/api/cart/$CustomerId/items" -Method Post -Headers $hC `
    -Body (@{ productId = $p.productId; quantity = 1 } | ConvertTo-Json) -ContentType "application/json"
$cart | ConvertTo-Json -Depth 6 | Set-Content (Join-Path $OutputDir "03-cart-operations.json") -Encoding UTF8

$order = Invoke-RestMethod "$BaseUrl/api/orders/$CustomerId/checkout" -Method Post -Headers $hC `
    -Body "{}" -ContentType "application/json"
$order | ConvertTo-Json -Depth 6 | Set-Content (Join-Path $OutputDir "04-checkout-order.json") -Encoding UTF8

Save-TextPng "Product creation (POST /api/products)" ($p | ConvertTo-Json -Depth 5) "01-product-create.png"
Save-TextPng "Product listing (GET /api/products)" ($list | ConvertTo-Json -Depth 5) "02-product-listing.png"
Save-TextPng "Cart operations (POST /api/cart/{id}/items)" ($cart | ConvertTo-Json -Depth 5) "03-cart-operations.png"
Save-TextPng "Checkout (POST /api/orders/{id}/checkout)" ($order | ConvertTo-Json -Depth 5) "04-checkout.png"
Save-TextPng "API Gateway" "Base URL: $BaseUrl`nHealth: GET /api/health`nAuth: POST /api/auth/token (Development)`nRoutes: /api/products, /api/cart, /api/orders, ..." "05-api-gateway.png"
Save-TextPng "Distributed tracing (Serilog + OpenTelemetry)" "Inspect service console logs for matching TraceId across ApiGateway → ProductService → ProductDetails/Inventory during catalog GET.`nCorrelationId middleware propagates on HttpClient outbound calls." "07-distributed-tracing.png"
Save-TextPng "RabbitMQ notification" "After checkout, Notification Service logs:`n  Order placed notification generated... OrderId=<guid>`nManagement UI: http://localhost:15672 (guest/guest), queue notification.order-placed`nCapture Docker logs: docker compose logs notification-service --tail 30" "06-rabbitmq-notification.png"
Save-TextPng "Docker containers" "Run: docker compose ps`nor Docker Desktop Containers view`nExpected: api-gateway, product-service, cart-service, order-service, rabbitmq, notification-service, ..." "08-docker-containers.png"

Write-Host "Artifacts saved to $OutputDir"