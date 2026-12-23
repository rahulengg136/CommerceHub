# CommerceHub — High-Level Design (HLD)

**Version:** 1.0  
**Last updated:** December 2026  
**Status:** Reflects the implemented .NET 10 microservices solution (in-memory persistence baseline; production persistence described as a target state).

---

## 1. Purpose and scope

This document describes the **high-level design** of **CommerceHub**, an e-commerce **backend** composed of independent microservices. It covers business intent, service boundaries, runtime architecture, integration patterns, data ownership, cross-cutting concerns, and evolution toward production-scale deployments.

**In scope:** Admin catalog management, customer browse/cart/checkout, order placement, inventory checks, and event-driven notifications.  
**Out of scope (current release):** Payment capture, shipping integrations, full identity provider (IdP), storefront UI, and multi-region active-active deployment.

Companion material: [ARCHITECTURE.md](../ARCHITECTURE.md) (solution overview), [AUTHENTICATION.md](./AUTHENTICATION.md) (JWT/RBAC).

---

## 2. Business requirements

### 2.1 Functional requirements

| ID | Requirement | Primary services |
|----|-------------|------------------|
| BR-01 | **Admin** can create and remove products in the catalog. | Product Service |
| BR-02 | **Admin** can define merchandising attributes (size, design, unit price, currency) per product. | Product Details Service |
| BR-03 | **Admin** can manage stock levels (add, update, reduce). | Inventory Service |
| BR-04 | **Customer** can browse products with **pagination**. | Product Service (+ Details/Inventory enrichment via HTTP) |
| BR-05 | **Customer** can add, update, and remove items in a **personal cart**. | Cart Service |
| BR-06 | **Customer** can **checkout** the cart to create an order (no payment step). | Order Service |
| BR-07 | Checkout must **validate** products, **verify** stock, **reduce inventory**, **persist** the order, **clear** the cart, and **notify** downstream systems asynchronously. | Order, Cart, Inventory, Product, Notification |
| BR-08 | **Customers** may only access their own cart and orders; **admins** manage catalog, details, and inventory. | All HTTP APIs + Gateway |
| BR-09 | Platform emits **human-readable notifications** when orders are placed (console/log sink in MVP). | Notification Service |

### 2.2 Non-functional requirements

| ID | Requirement | Design response |
|----|-------------|-----------------|
| NFR-01 | Single public entry point for clients | YARP API Gateway |
| NFR-02 | Loose coupling between bounded contexts | Database-per-service (logical); HTTP + messaging |
| NFR-03 | Observable request flows | Serilog + OpenTelemetry (correlation/trace propagation) |
| NFR-04 | Consistent API errors | RFC 7807 Problem Details via shared ASP.NET Core library |
| NFR-05 | Secure role-based access | JWT (HS256) + ownership policies on `customerId` routes |
| NFR-06 | Local/dev deploy without external DB | In-memory stores per service; automated tests without broker |
| NFR-07 | At-least-once event delivery with failure handling | RabbitMQ topic exchange, retry queue, DLQ |

---

## 3. Identified microservices and responsibilities

| Service | Responsibility | Client exposure |
|---------|----------------|-----------------|
| **API Gateway** | TLS edge (host-level), JWT validation, route-based proxying to five business APIs, dev token endpoint, gateway-level auth for `/api/*` | Public (`:5277` in Docker) |
| **Product Service** | Catalog aggregate: product identity, category, summary, active flag, admin CRUD, paginated listing; **enriches** reads with details/stock via HTTP | Via gateway |
| **Product Details Service** | Merchandising data: size, design, description, unit price, currency per `productId` | Via gateway |
| **Inventory Service** | Stock on hand and available quantity; add/update/reduce; conflict on insufficient stock | Via gateway (admin); Order Service (checkout) |
| **Cart Service** | Per-customer cart lines; resolves line pricing via Product Service HTTP | Via gateway |
| **Order Service** | Checkout **orchestration**, order persistence, order queries; publishes `OrderPlaced` | Via gateway |
| **Notification Service** | Consumes `OrderPlaced` from RabbitMQ; validates and deduplicates; logs notification | **Not** routed on gateway |
| **RabbitMQ** | Async event bus between Order Service (publisher) and Notification Service (consumer) | Internal |

### 3.1 Shared building blocks

| Library | Role |
|---------|------|
| `CommerceHub.Contracts` | Shared DTOs, domain models, integration events (`OrderPlacedEvent`), security claim names, service discovery constants |
| `CommerceHub.Messaging` | `IEventPublisher` / `IEventHandler<T>`, RabbitMQ topology (exchange, retry, DLQ), JSON envelopes |
| `CommerceHub.AspNetCore` | JWT authentication, RBAC, observability bootstrap, global exception handling, correlation ID middleware |

---

## 4. System context and architecture diagram

```mermaid
flowchart TB
    subgraph external["External actors"]
        Admin["Admin application"]
        Customer["Customer application"]
    end

    subgraph platform["CommerceHub platform"]
        GW["API Gateway<br/>YARP + JWT"]

        subgraph sync["Synchronous HTTP microservices"]
            PS["Product Service"]
            PDS["Product Details Service"]
            IS["Inventory Service"]
            CS["Cart Service"]
            OS["Order Service"]
        end

        subgraph async["Asynchronous messaging"]
            RMQ[("RabbitMQ")]
            NS["Notification Service"]
        end
    end

    Admin -->|HTTPS + JWT| GW
    Customer -->|HTTPS + JWT| GW

    GW --> PS
    GW --> PDS
    GW --> IS
    GW --> CS
    GW --> OS

    PS -->|enrich GET| PDS
    PS -->|enrich GET| IS
    CS -->|price lookup| PS
    OS -->|cart snapshot| CS
    OS -->|validate product| PS
    OS -->|reduce stock| IS

    OS -->|publish order.placed| RMQ
    RMQ -->|consume| NS
```

### 4.1 Deployment view (Docker Compose)

```mermaid
flowchart LR
    subgraph host["Host"]
        Client["Browser / Postman"]
        Port5277["localhost:5277"]
    end

    subgraph net["commercehub-net (bridge)"]
        GW["api-gateway:8080"]
        PS["product-service:8080"]
        PDS["product-details-service:8080"]
        IS["inventory-service:8080"]
        CS["cart-service:8080"]
        OS["order-service:8080"]
        NS["notification-service:8080"]
        RMQ["rabbitmq:5672"]
    end

    Client --> Port5277 --> GW
    GW --> PS & PDS & IS & CS & OS
    OS --> CS & IS & PS & RMQ
    NS --> RMQ
    PS --> PDS & IS
    CS --> PS
```

Only **api-gateway** publishes a host port; other services are reachable by **Compose DNS name** on the internal network.

---

## 5. Service interactions

### 5.1 Catalog read path (customer)

```mermaid
sequenceDiagram
    participant C as Customer
    participant GW as API Gateway
    participant PS as Product Service
    participant PDS as Product Details
    participant IS as Inventory

    C->>GW: GET /api/products?page=1&pageSize=20
    GW->>PS: forward + Authorization
    PS->>PS: load catalog page (local store)
    par Enrichment per item
        PS->>PDS: GET product details
        PS->>IS: GET inventory
    end
    PS-->>GW: ProductResponse[] with Details/Stock
    GW-->>C: 200 OK
```

Enrichment is **best-effort**: downstream failures surface as `FetchStatus: Unavailable` on nested objects rather than failing the entire catalog call.

### 5.2 Checkout path (synchronous orchestration)

```mermaid
sequenceDiagram
    participant C as Customer
    participant GW as API Gateway
    participant OS as Order Service
    participant CS as Cart Service
    participant PS as Product Service
    participant IS as Inventory Service
    participant RMQ as RabbitMQ
    participant NS as Notification Service

    C->>GW: POST /api/orders/{customerId}/checkout
    GW->>OS: forward JWT
    OS->>CS: GET cart
    alt cart unavailable
        OS-->>C: 502 Bad Gateway
    else empty cart
        OS-->>C: 400 Bad Request
    end
    loop each line
        OS->>PS: validate product (active)
        OS->>IS: read available quantity
    end
    loop each line
        OS->>IS: POST reduce stock
    end
    OS->>OS: persist order (snapshot lines)
    OS->>CS: clear cart
    OS->>RMQ: publish OrderPlaced (order.placed)
    OS-->>C: 201 Created
    RMQ-->>NS: deliver message (manual ack)
    NS->>NS: dedupe + log notification
```

**Compensation:** If stock reduction fails mid-loop, `CheckoutCompensator` **restores** prior reductions. Order persistence failure triggers the same compensation path.

**Publish semantics:** Order is committed before publish; publish failures are logged (order still returned to client). A future **outbox** pattern is recommended for guaranteed delivery.

---

## 6. API Gateway

**Technology:** ASP.NET Core + **YARP** (`ReverseProxy`).

| Concern | Behavior |
|---------|----------|
| **Routing** | Path-based routes to `/api/products`, `/api/product-details`, `/api/inventory`, `/api/cart/{**}`, `/api/orders/{**}` |
| **Clusters** | One cluster per downstream service; destinations use Compose DNS hostnames in Docker, localhost ports in local `appsettings.Development.json` |
| **Headers** | Copies incoming headers (including `Authorization`); forwards `X-Forwarded-*` |
| **Auth** | `GatewayApiAuthorizationMiddleware` requires authenticated callers for proxied APIs; Development-only `POST /api/auth/token` for test JWTs |
| **Errors** | `ForwarderErrorHandlingMiddleware` maps proxy failures (unreachable service) to structured problem responses |
| **Discovery filter** | `IProxyConfigFilter` can rewrite cluster addresses from `DownstreamServices` configuration at runtime |

Notification Service is intentionally **not** exposed through the gateway.

---

## 7. Service discovery

| Environment | Mechanism | Resolution |
|-------------|-----------|------------|
| **Docker Compose** | Embedded DNS on `commercehub-net` | Hostname = service name (e.g. `http://cart-service:8080`) |
| **Local `dotnet run`** | `appsettings.Development.json` | `localhost` with per-service ports |
| **Override** | Environment variables | `DownstreamServices__CartService`, `RabbitMQ__Host`, etc. |

No standalone registry (Consul/Eureka) is required for the baseline. **Kubernetes** would replace Compose DNS with ClusterIP Services and optional Ingress in a future deployment.

Verification script: `scripts/Verify-DockerServiceDiscovery.ps1`.

---

## 8. Synchronous vs asynchronous communication

| Pattern | When used | Protocol | Examples |
|---------|-----------|----------|----------|
| **Sync request/response** | Consistency-sensitive reads and checkout steps | HTTP/JSON + JWT | Cart read, stock reduce, product validation, catalog enrichment |
| **Async fire-and-forget** | Side effects that must not block HTTP | RabbitMQ topic publish | `OrderPlaced` after order commit |
| **No sync to Notification** | Decouple notification latency | — | Order API never calls Notification Service |

**Inter-service HTTP:** `IHttpClientFactory`, shared **Service** JWT via `ServiceAuthorizationDelegatingHandler`, correlation/trace propagation via `CorrelationIdDelegatingHandler`.

**Resilience (current):** Timeouts configured on downstream HTTP; explicit status mapping (502 cart unavailable, 409 stock). **Future:** Polly retries, circuit breakers, bulkheads on Order Service outbound clients.

---

## 9. RabbitMQ event flow

### 9.1 Topology

| Artifact | Name | Purpose |
|----------|------|---------|
| Events exchange | `commercehub.events` (topic, durable) | Route integration events by routing key |
| DLX exchange | `commercehub.events.dlx` (topic) | Dead-letter routing |
| Primary queue | `notification.order-placed` | Notification consumer |
| Retry queue | `notification.order-placed.retry` | TTL delay then re-route to main exchange |
| DLQ | `notification.order-placed.dlq` | Poison / max-retry messages |

**Routing key (implemented):** `order.placed` (`EventTypes.OrderPlaced`).

```mermaid
flowchart LR
    OS["Order Service<br/>IEventPublisher"]
    EX["commercehub.events<br/>(topic)"]
    Q["notification.order-placed"]
    RQ["notification.order-placed.retry"]
    DLX["commercehub.events.dlx"]
    DLQ["notification.order-placed.dlq"]
    NS["Notification Service<br/>OrderPlacedEventHandler"]

    OS -->|publish order.placed| EX
    EX --> Q
    Q -->|nack / retry| RQ
    RQ -->|TTL expired| EX
    Q -->|DLX| DLX --> DLQ
    Q -->|manual ack| NS
```

### 9.2 Message envelope and idempotency

Events inherit `IntegrationEvent`: `EventId`, `EventType`, `OccurredAt`, `CorrelationId`.  
`OrderPlacedEvent` carries `OrderId`, `Customer`, line items, `TotalAmount`, `Currency`, `PlacedAt`.

**Notification Service** uses `INotificationDedupStore` (`EventId` or `OrderId`) so duplicate deliveries do not duplicate side effects.

### 9.3 Extensibility (future publishers)

Contract defines additional event types (`product.created`, `inventory.updated`, etc.). Wiring additional publishers/consumers follows the same exchange + dedicated queue pattern.

---

## 10. Data ownership

Each microservice is the **system of record** for its entities. Cross-service references use **IDs only** (no foreign keys across databases).

| Service | Authoritative data | References (not owned) |
|---------|-------------------|-------------------------|
| Product Service | `Product` (id, name, category, summary, active, timestamps) | — |
| Product Details Service | Price, size, design, description per `productId` | `productId` |
| Inventory Service | Quantity on hand / available per `productId` | `productId` |
| Cart Service | Cart lines per `customerId` | `productId`, cached price snapshot on line |
| Order Service | `Order`, status, **immutable line snapshots** at placement | `customerId`, `productId` |
| Notification Service | Processed-event dedup keys (ephemeral) | Event payloads |

**Consistency model:**

- **Checkout:** Strong consistency **within** Order Service persistence after successful stock reductions; cross-service steps are **orchestrated** (not 2PC).
- **Catalog enrichment:** Eventually consistent views of price/stock; may be stale between read and checkout (revalidated at checkout).

```mermaid
erDiagram
    PRODUCT ||--o{ PRODUCT_DETAILS : "productId"
    PRODUCT ||--o| INVENTORY : "productId"
    CUSTOMER ||--o| CART : "customerId"
    CUSTOMER ||--o{ ORDER : "customerId"
    ORDER ||--|{ ORDER_LINE : contains

    PRODUCT {
        guid productId PK
        string name
        bool isActive
    }
    PRODUCT_DETAILS {
        guid productId PK
        decimal unitPrice
        string size
    }
    INVENTORY {
        guid productId PK
        int quantityAvailable
    }
    CART {
        guid customerId PK
    }
    ORDER {
        guid orderId PK
        guid customerId
        decimal totalAmount
    }
```

*(Logical model; physical stores are isolated per service.)*

---

## 11. Database selection and justification

### 11.1 Current implementation (assignment / demo)

| Store | Technology | Justification |
|-------|------------|---------------|
| All business services | **In-memory** dictionaries / repositories | Zero external infrastructure for development; fast CI tests; clear demonstration of bounded contexts without ORM coupling |
| Notification dedup | **In-memory** `ConcurrentDictionary` | Sufficient for single-instance consumer |
| Messaging | **RabbitMQ** (optional `RabbitMQ:Enabled=false` in tests) | Realistic async path without touching commerce data |

**Limitation:** Data is lost on restart; horizontal replication of a service **without** shared storage causes split-brain cart/order state.

### 11.2 Target production: database-per-service

| Service | Recommended store | Rationale |
|---------|-------------------|-----------|
| Product, Product Details, Inventory, Cart, Order | **PostgreSQL** (one database **per** service) | ACID transactions, rich querying, pagination, JSON columns for snapshots, mature .NET support (EF Core) |
| Order Service (optional) | PostgreSQL + **outbox table** | Reliable `OrderPlaced` emission with same transaction as order insert |
| Catalog hot reads (optional) | **Redis** read model | Cache paginated catalog JSON; invalidate on `ProductCreated` / details updated events |
| Notification audit (optional) | PostgreSQL or append-only log store | Persist notification history beyond console |

**Why not one shared database?** Violates microservice autonomy, couples schema migrations, and encourages hidden joins across contexts.

**Why PostgreSQL over NoSQL for orders/carts?** Checkout requires transactional invariants (single order row + line rows); relational model fits order history queries.

---

## 12. Security

### 12.1 Authentication

- **JWT Bearer**, symmetric **HS256**, shared `Authentication:Jwt` (Issuer, Audience, SigningKey ≥ 32 chars) across gateway and services.
- **Defense in depth:** Each service validates JWT; gateway additionally gates proxied routes.

### 12.2 Authorization (RBAC + ownership)

| Role | Capabilities |
|------|----------------|
| **Admin** | Product CRUD, product details, inventory management |
| **Customer** | Read catalog; cart and orders only when `customer_id` claim matches route `customerId` |
| **Service** | Machine identity for service-to-service HTTP (auto-generated dev token when not configured) |

Policies: `CommerceHubAuthorizationPolicies` (Admin, Customer, CustomerResource).  
Ownership: `CustomerOwnershipAuthorizationHandler` compares route `customerId` to `customer_id` claim.

### 12.3 Threat and hardening notes

| Topic | Current | Production recommendation |
|-------|---------|---------------------------|
| Secrets | Dev signing key in config | Azure Key Vault / AWS Secrets Manager; rotate keys |
| Transport | HTTP inside Compose network | TLS at ingress; mTLS or service mesh between services |
| Token issuance | Dev endpoint on gateway | Entra ID, Auth0, or dedicated Identity Service |
| Inventory admin APIs | Exposed via gateway | Network policies restricting reduce-stock to Order Service only |

Details: [AUTHENTICATION.md](./AUTHENTICATION.md).

---

## 13. Logging

**Stack:** **Serilog** with structured console output (ECS-friendly properties).

| Enrichment | Source |
|------------|--------|
| `service` | Per-service name at bootstrap |
| `CorrelationId` | `CorrelationIdMiddleware` / incoming header |
| `TraceId`, `SpanId` | OpenTelemetry + Serilog span enricher |

**Practices:**

- Information-level request completion logs on the gateway and services.
- Warning/error for downstream failures, publish failures, compensation.
- Notification Service logs generated notifications with `CustomerId`, `OrderId`, `OrderTotal`.

**Future:** Sink to Elasticsearch, Azure Monitor, or Datadog; log-based alerts on DLQ growth and checkout 5xx rate.

---

## 14. Tracing

**Stack:** **OpenTelemetry** .NET SDK — ASP.NET Core, `HttpClient`, and hosting instrumentation with **console exporters** in development.

| Capability | Behavior |
|------------|----------|
| W3C trace context | `traceparent` propagated on incoming requests and outbound `HttpClient` calls |
| End-to-end example | Gateway → Product Service → Product Details + Inventory (parallel child spans) |
| Checkout trace | Gateway → Order → Cart / Inventory / Product chains |
| Messaging | Publish span in Order Service; consumer handling in Notification Service (extend with RabbitMQ instrumentation in production) |

**Future:** OTLP exporter to Jaeger, Grafana Tempo, or Azure Application Insights; exemplars linked to metrics.

---

## 15. Exception handling

Centralized in **`CommerceHub.AspNetCore`**:

| Layer | Component | Behavior |
|-------|-----------|----------|
| Global handler | `CommerceHubGlobalExceptionHandler` | Maps unhandled exceptions to RFC 7807 Problem Details |
| MVC filter | `ProblemDetailsResultFilter` | Normalizes validation and domain errors |
| Contracts | Typed exceptions (`NotFoundException`, `ConflictException`, `BadRequestException`, etc.) | Predictable HTTP status codes |
| Gateway | Forwarder error middleware | Uniform response when downstream is unreachable |

Clients receive **`application/problem+json`** with title, status, and detail; sensitive stack traces stay server-side.

---

## 16. Scalability and reliability

### 16.1 Horizontal scaling

| Component | Scale strategy | Caveat with in-memory MVP |
|-----------|----------------|---------------------------|
| API Gateway | N stateless replicas behind load balancer | Safe today |
| Product, Details, Cart, Order | Scale out **after** externalizing state | Multiple replicas need shared DB/Redis |
| Notification Service | Competing consumers on `notification.order-placed` | Dedup store must be distributed (Redis/DB) |
| RabbitMQ | Cluster / quorum queues | Ops complexity; message durability |

### 16.2 Load balancing

- **Edge:** L4/L7 load balancer → multiple gateway instances.
- **YARP:** Multiple destinations per cluster (active-active); health probes remove unhealthy pods.
- **Compose baseline:** Single replica per service; DNS returns single A record.

### 16.3 Caching

| Layer | Use case | Invalidation |
|-------|----------|--------------|
| Gateway (future) | Response caching for `GET /api/products` | Short TTL + cache bust on admin writes |
| Redis read model (future) | Denormalized catalog page | `ProductCreated`, `ProductDetailsUpdated`, `InventoryUpdated` events |
| HTTP | `Cache-Control` on static product metadata | Versioned URLs |

### 16.4 Resilience patterns

| Pattern | Application |
|---------|-------------|
| **Compensating transaction** | Restore inventory after partial checkout failure |
| **Idempotent consumer** | Notification dedup by `EventId` |
| **Retry + DLQ** | RabbitMQ retry queue with TTL; manual investigation of DLQ |
| **Timeout** | Downstream HTTP timeouts prevent hung checkout |
| **Circuit breaker (planned)** | Stop hammering failed Inventory/Cart during outages |
| **Outbox (planned)** | Align order DB commit with `OrderPlaced` publish |
| **Saga (partial)** | Checkout orchestration with explicit phases and compensation |

### 16.5 Failure modes

| Failure | User impact | Mitigation |
|---------|-------------|------------|
| Inventory insufficient | 409 at checkout | No order persisted; no event |
| Cart service down | 502 at checkout | No partial order |
| Product Service down at checkout | 404/400 validation failure | Fail before stock mutation |
| RabbitMQ down | 201 order still returned | Logged publish error; outbox replay later |
| Duplicate `OrderPlaced` | None (MVP) | Consumer dedup |

---

## 17. Assumptions and constraints

1. Single currency per order line (USD default); tax and shipping are not modeled.
2. Payment authorization/capture is **not** implemented; checkout means **order placed**.
3. One active cart per authenticated customer (`customerId` from JWT).
4. Guest checkout is unsupported (JWT required).
5. Catalog pagination uses page/pageSize semantics with server-enforced limits.
6. Single-region deployment; no data residency partitioning.
7. Admin and customer share the same API surface with role-based authorization.
8. Product Details may exist independently of strict referential enforcement (validated at checkout).
9. Service restarts clear in-memory commerce data unless persistent stores are introduced.
10. RabbitMQ credentials in Compose are default **guest** (development only).

---

## 18. Future extensions

| Area | Extension |
|------|-----------|
| **Identity** | OIDC login; gateway exchanges code for JWT; refresh tokens |
| **Payments** | Payment Service; saga with authorize/capture; `PaymentFailed` compensation |
| **Shipping** | Fulfillment Service consuming `OrderPlaced` |
| **Search** | Elasticsearch indexed from product events |
| **BFF** | Gateway aggregation endpoints to reduce chatty mobile clients |
| **CI/CD** | Container registry, Helm charts, GitOps |
| **API versioning** | URL or header versioning on gateway routes |
| **Contract testing** | Pact between Order and Cart/Inventory clients |
| **Feature flags** | Gradual rollout of checkout rules |

---

## 19. Technology summary

| Layer | Choice |
|-------|--------|
| Runtime | .NET 10 |
| APIs | ASP.NET Core Web API, Swagger/OpenAPI |
| Gateway | YARP |
| Messaging | RabbitMQ 4.x (topic exchange) |
| Logging | Serilog |
| Tracing | OpenTelemetry |
| Security | JWT Bearer (HS256) |
| Testing | xUnit, `WebApplicationFactory` (`tests/CommerceHub.ServiceTests`) |
| Packaging | Docker / Docker Compose |

---

## 20. Document history

| Version | Date | Author | Changes |
|---------|------|--------|---------|
| 1.0 | 2026-12-23 | CommerceHub team | Initial HLD aligned with implemented solution |