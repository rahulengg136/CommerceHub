# CommerceHub — Solution Architecture

CommerceHub is an e-commerce **backend** composed of .NET 10 microservices. Clients (admin and customer applications) call a single entry point through **YARP**; services collaborate via **synchronous HTTP** for read/consistency paths and **RabbitMQ** for domain events. Each service owns its data in **in-process in-memory storage** (no shared database). **Docker Compose** provides runtime wiring and **DNS-based service discovery** using Compose service names as hostnames.

> **Scope of this document:** architecture and design only. Service projects, APIs, and infrastructure code are planned but not implemented yet.

---

## Goals and scope

| Actor | Capabilities |
|--------|----------------|
| **Admin** | Create and remove products; manage product details (size, price, design and related attributes). |
| **Customer** | Browse products with pagination; manage shopping cart; place orders (checkout). |
| **Platform** | Emit notifications from service events; log notifications to the console (Notification Service). |

Out of scope for the initial architecture (unless added later): payment gateways, shipping carriers, full identity provider (IdP), persistent databases, and frontend applications.

---

## Logical architecture (Mermaid)

```mermaid
flowchart TB
    subgraph clients["Clients"]
        Admin["Admin client"]
        Customer["Customer client"]
    end

    subgraph edge["Edge"]
        GW["YARP API Gateway<br/>JWT validation, routing, BFF-style aggregation optional"]
    end

    subgraph sync["Synchronous HTTP (request/response)"]
        PS["Product Service"]
        PDS["Product Details Service"]
        IS["Inventory Service"]
        CS["Cart Service"]
        OS["Order Service"]
    end

    subgraph async["Asynchronous messaging"]
        RMQ[("RabbitMQ<br/>topic/direct exchanges")]
        NS["Notification Service<br/>console sink"]
    end

    Admin --> GW
    Customer --> GW

    GW --> PS
    GW --> PDS
    GW --> IS
    GW --> CS
    GW --> OS

    PS -.->|optional admin flows| PDS
    OS -->|HTTP: reserve/release stock, cart snapshot| IS
    OS -->|HTTP: load cart, mark checked out| CS
    OS -->|HTTP: product + details for validation| PS
    OS -->|HTTP: enrich line items| PDS

    PS -->|publish ProductCreated, ProductRemoved| RMQ
    PDS -->|publish ProductDetailsUpdated| RMQ
    IS -->|publish InventoryAdjusted| RMQ
    CS -->|publish CartUpdated optional| RMQ
    OS -->|publish OrderPlaced| RMQ

    RMQ --> NS
```

### Checkout sequence (synchronous + event)

```mermaid
sequenceDiagram
    participant C as Customer via Gateway
    participant OS as Order Service
    participant CS as Cart Service
    participant IS as Inventory Service
    participant PDS as Product Details Service
    participant RMQ as RabbitMQ
    participant NS as Notification Service

    C->>OS: POST /orders/checkout (JWT)
    OS->>CS: GET cart (HTTP)
    OS->>PDS: GET details per line (HTTP)
    OS->>IS: POST reserve stock (HTTP)
    alt reservation OK
        OS->>OS: Create order (in-memory)
        OS->>CS: DELETE or mark cart checked out (HTTP)
        OS->>RMQ: Publish OrderPlaced
        RMQ-->>NS: Deliver OrderPlaced
        NS->>NS: Log notification to console
        OS-->>C: 201 Created + order id
    else insufficient stock
        OS-->>C: 409 Conflict
    end
```

---

## Service responsibilities

### YARP API Gateway

- **Role:** Single public HTTP entry; TLS termination at the host/reverse proxy in production; route to internal services.
- **Routing:** Path-based routes to Product, Product Details, Inventory, Cart, Order services (Notification Service is not exposed to clients).
- **Security:** Validate **JWT** (issuer, audience, signing key, lifetime); forward identity claims (`sub`, `role`) to downstream services via headers (e.g. `X-User-Id`, `X-User-Roles`) or propagate the `Authorization` header where services re-validate.
- **Cross-cutting:** Central **exception handling** middleware producing consistent problem details (`application/problem+json`); correlation id propagation (`traceparent`, `X-Correlation-Id`).
- **Observability:** Serilog request logging; OpenTelemetry instrumentation for ASP.NET Core and HttpClient.

### Product Service

- **Role:** Product **catalog aggregate root** — identity, name, description, lifecycle (active/removed), admin CRUD.
- **Admin APIs:** Add/remove products; list with pagination for customer-facing catalog views (may delegate display-enrichment to clients or gateway calling Product Details).
- **Data:** In-memory `Product` store keyed by `productId`.
- **Events (async):** `ProductCreated`, `ProductRemoved` (and optionally `ProductUpdated`) for downstream cache invalidation and notifications.

### Product Details Service

- **Role:** **Separately owned** merchandising attributes: size variants, unit price, design/SKU metadata, media references.
- **Admin APIs:** Create/update/delete details per product (or per variant).
- **Customer-facing:** Read APIs used by gateway or Order Service during checkout validation.
- **Data:** In-memory store keyed by `productId` / `variantId`.
- **Sync:** Product Service (or admin BFF via gateway) uses HTTP to create details when a product is onboarded.
- **Events:** `ProductDetailsUpdated` for notifications and optional read-model refresh.

### Inventory Service

- **Role:** Stock quantities per product or SKU; **reserve** on checkout, **commit** on order confirmation, **release** on failure/cancellation.
- **APIs:** Get availability (HTTP); reserve/release/commit (HTTP, called by Order Service).
- **Data:** In-memory stock ledger per `skuId` or `productId`.
- **Events:** `InventoryAdjusted`, `StockBelowThreshold` (optional).

### Cart Service

- **Role:** Per-customer cart (lines: product/variant, quantity).
- **APIs:** Get cart, add/update/remove lines (HTTP); cart scoped by `customerId` from JWT.
- **Data:** In-memory carts keyed by `customerId`.
- **Sync:** Order Service reads cart via HTTP at checkout; updates cart after successful order.
- **Events:** Optional `CartUpdated` (low priority for notifications).

### Order Service

- **Role:** Checkout orchestration and order persistence.
- **APIs:** Create order from cart (checkout); get order history (paginated).
- **Orchestration (HTTP):** Read cart → validate lines against Product Details and Inventory → reserve stock → persist order → clear cart.
- **Data:** In-memory orders keyed by `orderId`; index by `customerId`.
- **Events (async):** **`OrderPlaced`** (primary integration event) including order id, customer id, line summary, totals, timestamp.

### Notification Service

- **Role:** Subscribe to domain events; format human-readable notifications; **write to console** (Serilog/information level).
- **No public HTTP API** required for MVP (health endpoint only).
- **Messaging:** RabbitMQ consumer(s) bound to relevant queues (`OrderPlaced`, product/inventory events as needed).

### RabbitMQ

- **Role:** Event bus; at-least-once delivery; consumers idempotent where possible.
- **Suggested topology:**
  - Exchange: `commercehub.events` (topic).
  - Routing keys: `order.placed`, `product.created`, `product.removed`, `productdetails.updated`, `inventory.adjusted`.
  - Dedicated queues per consumer service (e.g. `notification.order-placed`).

---

## Data ownership (bounded contexts)

No shared database. Each service is the **system of record** for its entities. Cross-service references use **identifiers only** (`productId`, `variantId`, `customerId`, `orderId`).

| Service | Owns (authoritative) | Does not own |
|---------|----------------------|--------------|
| Product Service | `Product` (id, title, description, status) | Price, size matrix, stock levels |
| Product Details Service | Variants, price, design attributes | Product lifecycle title/description |
| Inventory Service | Quantity on hand, reservations | Product merchandising |
| Cart Service | Cart lines per customer | Orders, pricing source of truth |
| Order Service | `Order`, checkout state, snapshots | Live cart after checkout |
| Notification Service | Notification delivery log (optional in-memory dedup) | Any commerce master data |

**Consistency model:** **Eventual** across contexts. Checkout path uses **synchronous HTTP** plus local transaction in Order Service after successful reservations to avoid orphan orders without stock holds.

**Snapshots:** Order Service should store price/description **snapshots** on the order at placement time so later Product Details changes do not rewrite history.

---

## Communication patterns

| Interaction | Pattern | Technology | Example |
|-------------|---------|------------|---------|
| Client → backend | Sync HTTP | HTTPS → YARP → service | `GET /api/products?page=1` |
| Gateway → service | Sync HTTP | YARP cluster destinations | Compose DNS host `product-service` |
| Order → Cart, Inventory, Product Details | Sync HTTP | `HttpClient` + Polly (retries on transient errors) | Reserve stock, get cart |
| Domain events | Async messaging | RabbitMQ publish/subscribe | `OrderPlaced` |
| Service discovery | DNS | Docker Compose service names | `http://cart-service:8080` |

**Guidelines:**

- **Read paths** (catalog pagination, cart view, stock check): HTTP only; cache at gateway optional later.
- **Write paths that span contexts:** Orchestrated in Order Service for checkout; avoid distributed two-phase commit.
- **Notifications:** Never block HTTP responses waiting for Notification Service; publish event and return.

---

## Security architecture

### JWT

- **Issuance:** External stub or dedicated Auth service in future; for local dev, shared signing key in configuration (user secrets / env vars — not committed).
- **Gateway:** Validates token; rejects anonymous access to customer/admin routes per policy.
- **Services:** Trust gateway **or** validate JWT independently (recommended for defense in depth in production).
- **Roles:** `Admin` (product/details admin APIs), `Customer` (cart, checkout, browse). Admin routes return **403** for customers.

### Secrets and transport

- Compose internal network: HTTP between services; JWT still required on edge.
- Production assumption: mTLS or service mesh optional enhancement.

---

## Cross-cutting concerns (.NET 10)

Shared patterns (implemented later via class library or templates):

| Concern | Approach |
|---------|----------|
| **Logging** | Serilog: console sink in all services; enrich with `CorrelationId`, `ServiceName`, `UserId`. |
| **Tracing** | OpenTelemetry: ASP.NET Core + HttpClient + RabbitMQ instrumentation; export OTLP (Aspire dashboard, Jaeger, or console exporter in dev). |
| **Exceptions** | Middleware: map domain exceptions to HTTP status; unhandled → 500 with generic message; log full detail server-side. |
| **Health** | `GET /health` (liveness) and `GET /health/ready` (RabbitMQ connectivity where applicable). |

---

## Docker Compose and service discovery

Services run on a user-defined bridge network. **Hostname = Compose service name.**

| Compose service name | Intended host port (dev) | Responsibility |
|----------------------|--------------------------|----------------|
| `api-gateway` | 5000 | YARP |
| `product-service` | — (internal) | Catalog |
| `product-details-service` | — | Merchandising |
| `inventory-service` | — | Stock |
| `cart-service` | — | Carts |
| `order-service` | — | Orders / checkout |
| `notification-service` | — | Event consumer |
| `rabbitmq` | 5672, 15672 | Broker |

Downstream URLs in configuration (illustrative):

```text
ProductService__BaseUrl=http://product-service:8080
CartService__BaseUrl=http://cart-service:8080
```

YARP `appsettings` clusters use the same hostnames. No custom service registry is required for the assignment baseline.

---

## API surface (planned, via gateway)

Prefix all routes with `/api` at the gateway. Exact shapes are defined during implementation.

| Area | Method / route (illustrative) | Auth |
|------|-------------------------------|------|
| Products | `GET /products`, `POST /products`, `DELETE /products/{id}` | Customer read / Admin write |
| Details | `GET /products/{id}/details`, `PUT /products/{id}/details` | Customer read / Admin write |
| Inventory | `GET /inventory/{skuId}` | Internal or Admin |
| Cart | `GET /cart`, `POST /cart/items`, `PATCH /cart/items/{id}`, `DELETE /cart/items/{id}` | Customer |
| Orders | `POST /orders/checkout`, `GET /orders`, `GET /orders/{id}` | Customer |

Inventory reserve/commit endpoints may be **internal-only** (not routed through public gateway) and called only by Order Service network policies in hardened deployments.

---

## Assumptions

1. **Single region, single logical deployment**; no multi-tenant isolation beyond JWT `sub`.
2. **In-memory storage** resets on service restart; acceptable for development and demos.
3. **One cart per customer**; no guest checkout without JWT.
4. **Currency and tax** are simplified (single currency; tax included or ignored in v1).
5. **Payment capture** is out of scope; checkout creates an order in `Placed` state.
6. **Idempotency:** Checkout may accept `Idempotency-Key` header in a future iteration to prevent duplicate orders.
7. **RabbitMQ** is available before Notification and publishing services mark themselves ready.
8. **Admin and customer** use the same API surface with role-based authorization.
9. Product catalog pagination is **cursor or page/pageSize**; default page size TBD (e.g. 20).
10. **No shared ORM database**; EF Core in-memory provider or plain dictionaries per service if ORM is used later.

---

## Scalability and reliability considerations

### Horizontal scaling

- **Stateless services** (Gateway, Product, Details, Order orchestrator logic) scale behind a load balancer **if** in-memory stores are replaced with distributed caches/databases.
- **In-memory MVP:** scaling replicas **without** sticky sessions **breaks** data consistency; treat each service as single instance until persistence is added.

### Messaging

- RabbitMQ clustering and mirrored/quorum queues for HA in production.
- Consumers (Notification) scale with competing consumers on the same queue; ensure idempotent handling (e.g. dedupe by `eventId`).

### Performance

- Pagination on catalog and order history avoids large payloads.
- HTTP connection pooling via `IHttpClientFactory`; timeouts and circuit breakers on Order → Inventory/Cart calls.
- Hot read paths (product list) can later add Redis read models fed by `ProductCreated` events.

### Failure modes

| Failure | Mitigation |
|---------|------------|
| Inventory reservation fails | Checkout fails; no `OrderPlaced` event; return 409 to client. |
| Cart service down | Checkout unavailable; degrade with 503; do not partial-commit. |
| RabbitMQ down | Order Service may still persist order; use outbox pattern later to replay `OrderPlaced`; MVP may log publish failure and rely on ops intervention. |
| Duplicate `OrderPlaced` delivery | Notification Service logs duplicate with dedup key. |

### Observability at scale

- OpenTelemetry traces link gateway → order → downstream HTTP and publish span.
- Structured logs aggregate by `traceId` for support workflows.

---

## Planned solution layout (not implemented)

Repository structure for upcoming work:

```text
CommerceHub/
├── ARCHITECTURE.md
├── README.md
├── docker-compose.yml
├── src/
│   ├── Gateway/                    # YARP API Gateway
│   ├── Services/
│   │   ├── Product/
│   │   ├── ProductDetails/
│   │   ├── Inventory/
│   │   ├── Cart/
│   │   ├── Order/
│   │   └── Notification/
│   └── BuildingBlocks/             # JWT helpers, messaging abstractions, OTel bootstrap
├── tests/
└── CommerceHub.sln
```

---

## Event catalog (initial)

| Event | Publisher | Key payload fields | Consumers |
|-------|-----------|-------------------|-----------|
| `OrderPlaced` | Order Service | `orderId`, `customerId`, `lines[]`, `total`, `occurredAt` | Notification Service |
| `ProductCreated` | Product Service | `productId`, `name` | Notification (optional) |
| `ProductRemoved` | Product Service | `productId` | Notification (optional) |
| `ProductDetailsUpdated` | Product Details Service | `productId`, `variantIds` | Notification (optional) |
| `InventoryAdjusted` | Inventory Service | `skuId`, `quantity` | Notification (optional) |

All events should carry `eventId`, `eventType`, `occurredAt`, and `correlationId` for tracing.

---

## References and technology choices

| Component | Choice |
|-----------|--------|
| Runtime | .NET 10 |
| API gateway | YARP (`Yarp.ReverseProxy`) |
| Messaging | RabbitMQ (official .NET client or MassTransit — decision at implementation) |
| Logging | Serilog |
| Tracing | OpenTelemetry .NET SDK |
| Security | JWT Bearer authentication |

---

## Revision history

| Date | Change |
|------|--------|
| 2026-12-21 | Initial architecture document (design only; services not implemented). |