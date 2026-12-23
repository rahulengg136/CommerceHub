# CommerceHub

**CommerceHub** is an e-commerce **backend** built with **.NET 10** microservices: product catalog, merchandising details, inventory, shopping cart, order checkout, and **RabbitMQ**-driven notifications. Clients use a single **YARP API Gateway** entry point with **JWT** role-based security, structured **Serilog** logging, and **OpenTelemetry** distributed tracing.

---

## Project overview

| Area | Description |
|------|-------------|
| **Problem** | Decompose a monolithic storefront backend into bounded contexts with clear data ownership, sync HTTP for checkout consistency, and async events for side effects. |
| **Solution** | Seven deployable APIs + shared libraries (`CommerceHub.Contracts`, `CommerceHub.Messaging`, `CommerceHub.AspNetCore`) orchestrated via Docker Compose. |
| **Persistence** | In-memory stores per service (demo/assignment); designed for database-per-service in production (see HLD). |
| **Tests** | 25 xUnit tests (`tests/CommerceHub.ServiceTests`) — no external database or broker required. |

---

## Architecture

```mermaid
flowchart LR
    Client["Clients"] --> GW["API Gateway :5277"]
    GW --> PS["Product"]
    GW --> PDS["Product Details"]
    GW --> IS["Inventory"]
    GW --> CS["Cart"]
    GW --> OS["Order"]
    PS --> PDS
    PS --> IS
    CS --> PS
    OS --> CS & IS & PS
    OS --> RMQ[("RabbitMQ")]
    RMQ --> NS["Notification"]
```

- **High-level design:** [docs/HIGH_LEVEL_DESIGN.md](./docs/HIGH_LEVEL_DESIGN.md) (business requirements, data ownership, scalability).
- **Architecture reference:** [ARCHITECTURE.md](./ARCHITECTURE.md)
- **CI/CD pipeline:** [docs/CI_CD.md](./docs/CI_CD.md) — GitHub Actions, Docker images, GHCR, deployment.
- **Authentication:** [docs/AUTHENTICATION.md](./docs/AUTHENTICATION.md)

**Screenshot evidence:** [docs/screenshots/](./docs/screenshots/) (see [CAPTURE_CHECKLIST.md](./docs/screenshots/CAPTURE_CHECKLIST.md)).

---

## Prerequisites

| Tool | Version / notes |
|------|-----------------|
| [.NET SDK](https://dotnet.microsoft.com/download) | **10.0** or newer |
| [Docker Desktop](https://www.docker.com/products/docker-desktop/) | For full stack + RabbitMQ (recommended for assignment demo) |
| **Git** | Clone and CI |
| **Postman** (optional) | Import collection under `postman/` |
| **PowerShell** | Demo and screenshot scripts on Windows |

---

## Setup (local development)

### 1. Clone and build

```bash
git clone <repository-url>
cd CommerceHub
dotnet build EcommerceMicroservices.sln
```

### 2. Option A — Docker Compose (recommended)

Runs **all services + RabbitMQ** with Compose DNS service discovery:

```bash
docker compose up --build
```

| Endpoint | URL |
|----------|-----|
| **API Gateway (client API)** | **http://localhost:5277** |
| RabbitMQ management | http://localhost:15672 (guest / guest) |

Stop: `docker compose down`

Verify discovery: `.\scripts\Verify-DockerServiceDiscovery.ps1`

### 3. Option B — Multiple `dotnet run` processes

```powershell
.\scripts\Start-AllServices.ps1
```

Starts Dev Portal, gateway, and microservices on localhost ports (see script). For **OrderPlaced** notifications, also run RabbitMQ (e.g. `docker run -p 5672:5672 -p 15672:15672 rabbitmq:4-management`).

### 4. Get a JWT (Development)

```http
POST http://localhost:5277/api/auth/token
Content-Type: application/json

{ "subject": "admin.demo", "role": "Admin" }
```

Customer example (use this `customerId` for cart/order routes):

```json
{
  "subject": "customer.demo",
  "role": "Customer",
  "customerId": "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee"
}
```

PowerShell: `.\scripts\New-CommerceHubJwt.ps1 -Role Customer -CustomerId 'aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee'`

---

## API Gateway URL

All **client** traffic should target:

**`http://localhost:5277/api/...`**

| Route prefix | Downstream service |
|--------------|-------------------|
| `/api/products` | Product Service |
| `/api/product-details` | Product Details Service |
| `/api/inventory` | Inventory Service |
| `/api/cart/{customerId}` | Cart Service |
| `/api/orders/{customerId}` | Order Service |

Notification Service is **not** exposed on the gateway.

---

## Service descriptions

| Service | Responsibility | Storage |
|---------|----------------|---------|
| **ApiGateway** | YARP reverse proxy, JWT validation, dev token endpoint | Stateless |
| **ProductService** | Catalog CRUD, pagination, enriches reads with details/stock | In-memory products |
| **ProductDetailsService** | Size, design, price, currency per product | In-memory details |
| **InventoryService** | Stock levels; reduce on checkout | In-memory inventory |
| **CartService** | Per-customer cart lines; pricing via Product Service | In-memory carts |
| **OrderService** | Checkout orchestration; publishes `order.placed` | In-memory orders |
| **NotificationService** | Consumes `OrderPlaced`; logs notifications | In-memory dedup |
| **RabbitMQ** | Topic exchange `commercehub.events`, retry + DLQ | Broker |

**Shared libraries**

- `CommerceHub.Contracts` — DTOs, events, security constants  
- `CommerceHub.Messaging` — RabbitMQ publisher/consumer abstractions  
- `CommerceHub.AspNetCore` — JWT, observability, global exception handling  

**Solution layout**

| Project | Path |
|---------|------|
| ApiGateway | `src/ApiGateway` |
| ProductService | `src/ProductService` |
| ProductDetailsService | `src/ProductDetailsService` |
| InventoryService | `src/InventoryService` |
| CartService | `src/CartService` |
| OrderService | `src/OrderService` |
| NotificationService | `src/NotificationService` |
| DevPortal | `src/DevPortal` (local links to Swagger) |
| Tests | `tests/CommerceHub.ServiceTests` |

---

## Postman collection

1. Import **`postman/CommerceHub.postman_collection.json`**.
2. Import **`postman/CommerceHub.Local.postman_environment.json`**.
3. Set environment **`BaseUrl`** to `http://localhost:5277`.
4. Run **Auth → Get Admin Token** / **Get Customer Token** (or use gateway `POST /api/auth/token`).
5. Execute folder **Commerce Flow** in order: product → details → inventory → cart → checkout.

Tokens are stored in environment variables **`AdminToken`** and **`CustomerToken`**.

---

## Testing

### Automated (CI and local)

```bash
dotnet test tests/CommerceHub.ServiceTests/CommerceHub.ServiceTests.csproj
```

Covers product CRUD/pagination, details, inventory, cart, checkout orchestration, JWT failures, Product→downstream integration, RabbitMQ publish/consume (in-process stubs), and downstream-unavailable enrichment.

### Manual end-to-end demo

With the gateway running:

```powershell
.\scripts\Run-AssignmentDemo.ps1
```

Capture assignment screenshots and JSON artifacts:

```powershell
.\scripts\Capture-AssignmentScreenshots.ps1
```

### Observability check

1. `docker compose up` (or Start-AllServices).  
2. Call `GET http://localhost:5277/api/products?page=1&pageSize=5` with a customer token.  
3. Compare **TraceId** in logs across ApiGateway, ProductService, ProductDetailsService, and InventoryService.  
4. After checkout, inspect **notification-service** logs for `Order placed notification generated`.

---

## Docker Compose commands

| Command | Purpose |
|---------|---------|
| `docker compose up --build` | Build images and start stack |
| `docker compose up -d` | Detached mode |
| `docker compose ps` | Container status (screenshot evidence) |
| `docker compose logs -f order-service` | Follow order/checkout logs |
| `docker compose logs -f notification-service` | RabbitMQ consumer / notification logs |
| `docker compose down` | Stop and remove containers |

---

## CI/CD

GitHub Actions workflow [`.github/workflows/ci-cd.yml`](./.github/workflows/ci-cd.yml):

1. Checkout → restore → compile (Release)  
2. Unit tests  
3. Build and push Docker images to **GHCR** (on push to `main`)  
4. Deployment placeholder (Compose/Kubernetes)

Diagram: [docs/CI_CD.md](./docs/CI_CD.md).

---

## Documentation index

| Document | Content |
|----------|---------|
| [docs/HIGH_LEVEL_DESIGN.md](./docs/HIGH_LEVEL_DESIGN.md) | Full HLD (Word: `pandoc docs/HIGH_LEVEL_DESIGN.md -o docs/CommerceHub-HLD.docx`) |
| [docs/CI_CD.md](./docs/CI_CD.md) | Pipeline architecture |
| [docs/AUTHENTICATION.md](./docs/AUTHENTICATION.md) | JWT roles and tokens |
| [docs/screenshots/CAPTURE_CHECKLIST.md](./docs/screenshots/CAPTURE_CHECKLIST.md) | Assignment screenshot guide |

---

## License / assignment

Academic microservices assignment — CommerceHub sample implementation.