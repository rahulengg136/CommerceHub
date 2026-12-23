# CommerceHub

E-commerce backend microservices on **.NET 10**: catalog, merchandising details, inventory, cart, order checkout, and event-driven notifications behind a **YARP** API gateway.

## Documentation

- **[ARCHITECTURE.md](./ARCHITECTURE.md)** — service boundaries, data ownership, sync/async communication, security, observability, Docker Compose discovery, assumptions, and scalability notes.

## Solution

Open and build:

```bash
dotnet build EcommerceMicroservices.sln
```

### Automated tests

xUnit integration and unit tests live in `tests/CommerceHub.ServiceTests`. They use `WebApplicationFactory`, in-memory stores only, `RabbitMQ:Enabled=false`, and stubbed messaging (no database or broker required):

```bash
dotnet test tests/CommerceHub.ServiceTests/CommerceHub.ServiceTests.csproj
```

| Project | Path |
|---------|------|
| ApiGateway (YARP) | `src/ApiGateway` |
| ProductService | `src/ProductService` |
| ProductDetailsService | `src/ProductDetailsService` |
| InventoryService | `src/InventoryService` |
| CartService | `src/CartService` |
| OrderService | `src/OrderService` |
| NotificationService | `src/NotificationService` |

Each service is an independent `net10.0` Web API with `Controllers`, `DTOs`, `Models`, `Interfaces`, `Services`, and `Infrastructure` folders. Business logic is not implemented yet; Swagger and DI scaffolding are in place.

**`src/CommerceHub.Contracts`** is a dependency-free class library with shared integration models, HTTP DTOs, and messaging events (`OrderPlacedEvent`, `ProductCreatedEvent`, `InventoryUpdatedEvent`). Microservices reference it; it references no service projects.

**`src/CommerceHub.Messaging`** provides RabbitMQ `IEventPublisher` / `IEventHandler<T>` abstractions, JSON envelope serialization, durable topology (exchange, retry queue, DLQ), manual acks, and retry/dead-letter handling. Order Service publishes; Notification Service consumes `OrderPlacedEvent`.

## Status

Architecture documented in `ARCHITECTURE.md`.

### Run with Docker

From the repository root (requires Docker Desktop or Docker Engine):

```bash
docker compose up --build
```

- **Client API:** `http://localhost:5277/api/...` (only the API gateway is published)
- **RabbitMQ management:** `http://localhost:15672` (guest / guest)

Inter-service calls use **Docker Compose DNS** (`product-service`, `cart-service`, etc. on port `8080`). Defaults live in each service’s `appsettings.json`; local `dotnet run` uses `appsettings.Development.json` (localhost). Override any target with `DownstreamServices__*` or `RabbitMQ__Host` environment variables.

After the stack is up: `.\scripts\Verify-DockerServiceDiscovery.ps1`

### Authentication

JWT roles (**Admin**, **Customer**, **Service**) and test token generation are documented in [`docs/AUTHENTICATION.md`](docs/AUTHENTICATION.md). Postman: import [`postman/CommerceHub.postman_collection.json`](postman/CommerceHub.postman_collection.json) and [`postman/CommerceHub.Local.postman_environment.json`](postman/CommerceHub.Local.postman_environment.json) (gateway **BaseUrl** `http://localhost:5277`).

### Observability (local)

All APIs use **Serilog** (structured console logs with `service`, `CorrelationId`, `TraceId`, `SpanId`) and **OpenTelemetry** tracing/metrics with **console exporters**. W3C `traceparent` propagates on HTTP (including gateway → microservice and service → service via `HttpClient` instrumentation).

Demo end-to-end trace: start the stack, call `GET http://localhost:5277/api/products/{id}` (or list products), then compare console output across **ApiGateway**, **ProductService**, **ProductDetailsService**, and **InventoryService** for the same `trace` value.

## Quick reference — services

| Service | Purpose |
|---------|---------|
| API Gateway (YARP) | Routing, JWT, centralized exception handling |
| Product Service | Admin catalog CRUD; paginated product listing |
| Product Details Service | Size, price, design (variants) |
| Inventory Service | Stock levels and reservations (HTTP) |
| Cart Service | Customer carts (HTTP) |
| Order Service | Checkout orchestration; publishes `OrderPlaced` |
| Notification Service | Consumes events; logs to console |
| RabbitMQ | Async domain events |