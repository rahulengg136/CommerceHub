# CI/CD architecture — CommerceHub

GitHub Actions pipeline defined in [`.github/workflows/ci-cd.yml`](../.github/workflows/ci-cd.yml).

## Pipeline diagram

```mermaid
flowchart TB
    subgraph trigger["Triggers"]
        PUSH["Push to main / develop"]
        PR["Pull request"]
    end

    subgraph gha["GitHub Actions"]
        CHECKOUT1["actions/checkout<br/>Source checkout"]
        SETUP["setup-dotnet<br/>.NET 10 SDK"]
        RESTORE["dotnet restore"]
        BUILD["dotnet build<br/>Release compile"]
        TEST["dotnet test<br/>CommerceHub.ServiceTests"]
    end

    subgraph docker_job["Docker job (push only)"]
        CHECKOUT2["Checkout"]
        LOGIN["docker/login-action<br/>GHCR"]
        BUILDIMG["docker/build-push-action<br/>Per-service Dockerfile"]
    end

    subgraph registry["Image registry"]
        GHCR[("GitHub Container Registry<br/>ghcr.io")]
    end

    subgraph deploy_job["Deploy job (main only)"]
        CD["Environment: staging"]
        COMPOSE["docker compose pull / up<br/>or Kubernetes rollout"]
    end

    subgraph runtime["Target runtime"]
        HOST["VM / AKS / ECS host"]
        STACK["CommerceHub containers<br/>+ RabbitMQ"]
    end

    PUSH --> CHECKOUT1
    PR --> CHECKOUT1
    CHECKOUT1 --> SETUP --> RESTORE --> BUILD --> TEST

    TEST -->|push event| CHECKOUT2
    CHECKOUT2 --> LOGIN --> BUILDIMG
    BUILDIMG --> GHCR

    GHCR --> CD
    CD --> COMPOSE --> HOST --> STACK
```

## Stages

| Stage | Purpose | Artifact |
|-------|---------|----------|
| **Restore** | NuGet packages for solution + test project | Cached packages on runner |
| **Compile** | `Release` build of all microservices and libraries | `bin/Release` outputs |
| **Unit tests** | xUnit via `WebApplicationFactory` (no DB/broker) | Test report in Actions log |
| **Docker build** | Seven service images from repo-root context | Tags `:latest` and `:${{ github.sha }}` |
| **Registry push** | Publish to GHCR on `main`/`master` | Immutable image digests |
| **Deploy** | Placeholder for Compose/Kubernetes | Running stack on staging |

## Service images

| Image name suffix | Dockerfile |
|-------------------|------------|
| `commercehub-api-gateway` | `src/ApiGateway/Dockerfile` |
| `commercehub-product-service` | `src/ProductService/Dockerfile` |
| `commercehub-product-details-service` | `src/ProductDetailsService/Dockerfile` |
| `commercehub-inventory-service` | `src/InventoryService/Dockerfile` |
| `commercehub-cart-service` | `src/CartService/Dockerfile` |
| `commercehub-order-service` | `src/OrderService/Dockerfile` |
| `commercehub-notification-service` | `src/NotificationService/Dockerfile` |

RabbitMQ uses the official `rabbitmq:4-management` image from Docker Hub (not built in CI).

## Secrets and configuration (deployment)

| Secret / variable | Used for |
|-------------------|----------|
| `GITHUB_TOKEN` | GHCR login from Actions |
| `Authentication__Jwt__SigningKey` | Production JWT signing (override dev key) |
| `RabbitMQ__UserName` / `RabbitMQ__Password` | Broker credentials |
| `DownstreamServices__*` | Cluster DNS URLs in Kubernetes |

## Local parity

Developers run the same tests locally:

```bash
dotnet test tests/CommerceHub.ServiceTests/CommerceHub.ServiceTests.csproj
docker compose up --build
```