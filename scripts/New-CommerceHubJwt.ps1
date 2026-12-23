param(
    [Parameter(Mandatory = $true)]
    [ValidateSet("Admin", "Customer", "Service")]
    [string] $Role,

    [Guid] $CustomerId,

    [string] $Subject,

    [string] $GatewayBaseUrl = "http://localhost:5277"
)

$ErrorActionPreference = "Stop"

if ($Role -eq "Customer" -and $CustomerId -eq [Guid]::Empty) {
    throw "CustomerId is required when Role is Customer."
}

if ([string]::IsNullOrWhiteSpace($Subject)) {
    $Subject = switch ($Role) {
        "Admin" { "admin.cli" }
        "Customer" { "customer.cli" }
        "Service" { "commercehub-service" }
    }
}

$body = @{
    subject = $Subject
    role    = $Role
}

if ($Role -eq "Customer") {
    $body.customerId = $CustomerId.ToString()
}

$response = Invoke-RestMethod -Method Post -Uri "$GatewayBaseUrl/api/auth/token" -ContentType "application/json" -Body ($body | ConvertTo-Json)
Write-Output $response.accessToken