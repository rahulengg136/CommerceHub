# End-to-end CommerceHub demo through the API Gateway (JWT + catalog → cart → checkout).
param(
    [string] $BaseUrl = "http://localhost:5277",
    [Guid] $CustomerId = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"
)

$ErrorActionPreference = "Stop"

function Wait-Gateway {
    param([string] $Url, [int] $MaxSeconds = 90)
    $deadline = (Get-Date).AddSeconds($MaxSeconds)
    while ((Get-Date) -lt $deadline) {
        try {
            Invoke-RestMethod -Uri "$Url/api/health" -Method Get -TimeoutSec 3 | Out-Null
            return $true
        }
        catch {
            Start-Sleep -Seconds 2
        }
    }
    return $false
}

function Get-DevToken {
    param([string] $Role, [Guid] $CustId = [Guid]::Empty)
    $body = @{ subject = "assignment.demo"; role = $Role }
    if ($CustId -ne [Guid]::Empty) { $body.customerId = $CustId.ToString() }
    $resp = Invoke-RestMethod -Uri "$BaseUrl/api/auth/token" -Method Post -Body ($body | ConvertTo-Json) -ContentType "application/json"
    return $resp.accessToken
}

Write-Host "Waiting for gateway at $BaseUrl ..."
if (-not (Wait-Gateway -Url $BaseUrl)) {
    throw "Gateway not reachable. Run 'docker compose up --build' or scripts/Start-AllServices.ps1 (and RabbitMQ for notifications)."
}

$adminToken = Get-DevToken -Role Admin
$customerToken = Get-DevToken -Role Customer -CustId $CustomerId

$headersAdmin = @{ Authorization = "Bearer $adminToken" }
$headersCustomer = @{ Authorization = "Bearer $customerToken" }

Write-Host "`n=== 1. Create product (Admin) ==="
$product = Invoke-RestMethod -Uri "$BaseUrl/api/products" -Method Post -Headers $headersAdmin `
    -Body (@{ name = "Assignment Demo Shoe"; category = "Footwear"; summary = "Demo product" } | ConvertTo-Json) `
    -ContentType "application/json"
$product | ConvertTo-Json -Depth 6

Write-Host "`n=== 2. Product details + inventory ==="
Invoke-RestMethod -Uri "$BaseUrl/api/product-details" -Method Post -Headers $headersAdmin `
    -Body (@{
        productId = $product.productId
        size = "42"
        design = "Classic"
        unitPrice = 79.99
        currency = "USD"
        description = "Assignment demo"
    } | ConvertTo-Json) -ContentType "application/json" | Out-Null

Invoke-RestMethod -Uri "$BaseUrl/api/inventory" -Method Post -Headers $headersAdmin `
    -Body (@{ productId = $product.productId; quantity = 50 } | ConvertTo-Json) `
    -ContentType "application/json" | Out-Null

Write-Host "`n=== 3. List products (Customer) ==="
$list = Invoke-RestMethod -Uri "$BaseUrl/api/products?page=1&pageSize=10" -Method Get -Headers $headersCustomer
$list | ConvertTo-Json -Depth 6

Write-Host "`n=== 4. Cart — add item ==="
Invoke-RestMethod -Uri "$BaseUrl/api/cart/$CustomerId/items" -Method Post -Headers $headersCustomer `
    -Body (@{ productId = $product.productId; quantity = 2 } | ConvertTo-Json) `
    -ContentType "application/json" | ConvertTo-Json -Depth 6

Write-Host "`n=== 5. Checkout ==="
$order = Invoke-RestMethod -Uri "$BaseUrl/api/orders/$CustomerId/checkout" -Method Post -Headers $headersCustomer `
    -Body (@{} | ConvertTo-Json) -ContentType "application/json"
$order | ConvertTo-Json -Depth 6

Write-Host "`nDemo complete. Check Notification Service logs for OrderPlaced consumption (requires RabbitMQ)."
Write-Host "Gateway base URL: $BaseUrl"