# JWT authentication & authorization

CommerceHub uses **symmetric HS256 JWTs** with shared `Authentication:Jwt` settings across the **API Gateway** and every microservice. Role claims use `http://schemas.microsoft.com/ws/2008/06/identity/claims/role`.

## Roles

| Role | Capabilities |
|------|----------------|
| **Admin** | Create/delete products, manage product details, manage inventory |
| **Customer** | View catalog, manage **own** cart and orders (`customer_id` claim must match route `customerId`) |
| **Service** | Machine identity for inter-service HTTP (not for external clients) |

## Generate test tokens (Development)

### Option A — Gateway token endpoint (recommended)

```http
POST http://localhost:5277/api/auth/token
Content-Type: application/json

{
  "subject": "admin.demo",
  "role": "Admin"
}
```

Customer (use a stable GUID for cart/order routes):

```json
{
  "subject": "customer.demo",
  "role": "Customer",
  "customerId": "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"
}
```

Service principal (orchestration):

```json
{
  "subject": "commercehub-service",
  "role": "Service"
}
```

Copy `accessToken` from the response and send:

`Authorization: Bearer <accessToken>`

> `POST /api/auth/token` is **disabled outside Development**.

### Option B — PowerShell helper

```powershell
.\scripts\New-CommerceHubJwt.ps1 -Role Customer -CustomerId 'aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee'
```

## Calling APIs

- **Gateway (client-facing):** `http://localhost:5277/api/...` with Bearer token.
- **Direct service URL** (local dev): same JWT is accepted on each service port when using `dotnet run`.

Unauthorized → `401` problem+json. Wrong role or another customer’s cart/order → `403`.

## Configuration

`appsettings.json` / environment variables (Docker Compose sets these via `Authentication__Jwt__*`):

| Key | Description |
|-----|-------------|
| `Authentication:Jwt:Issuer` | Token issuer (`CommerceHub`) |
| `Authentication:Jwt:Audience` | Audience (`CommerceHub.Api`) |
| `Authentication:Jwt:SigningKey` | **≥ 32 characters** — override in production |
| `Authentication:Jwt:ServiceToken` | Optional fixed service bearer; auto-generated at startup when empty |

## Postman

Import:

- [`postman/CommerceHub.postman_collection.json`](../postman/CommerceHub.postman_collection.json)
- [`postman/CommerceHub.Local.postman_environment.json`](../postman/CommerceHub.Local.postman_environment.json)

Environment variables: **BaseUrl** (`http://localhost:5277`), **AdminToken**, **CustomerToken** (set automatically by the Authentication folder). Run **01 - Authentication** before other folders.