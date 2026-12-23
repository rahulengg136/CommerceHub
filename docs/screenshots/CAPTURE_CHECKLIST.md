# Screenshot evidence checklist

Automated API captures: run from repo root (gateway must be up):

```powershell
.\scripts\Capture-AssignmentScreenshots.ps1
```

This writes JSON + PNG summaries under `docs/screenshots/`. Supplement with **manual** captures where noted.

| File | What to show | How |
|------|----------------|-----|
| `01-product-create.png` | Admin creates product | Auto script or Postman **Create Product** |
| `02-product-listing.png` | Paginated catalog | Auto script or Postman **List Products** |
| `03-cart-operations.png` | Add to cart | Auto script or Postman **Add Cart Item** |
| `04-checkout.png` | Order created | Auto script or Postman **Checkout** |
| `05-api-gateway.png` | Gateway routing | Postman `BaseUrl` = `http://localhost:5277` or successful proxied call |
| `06-rabbitmq-notification.png` | Event consumed | `docker compose logs notification-service` showing *Order placed notification generated* **or** RabbitMQ UI queue `notification.order-placed` |
| `07-distributed-tracing.png` | Same TraceId across services | Docker compose logs filtered by trace id after catalog GET |
| `08-docker-containers.png` | All containers healthy | `docker compose ps` or Docker Desktop |

## Optional Word/PDF submission

Export HLD: `pandoc docs/HIGH_LEVEL_DESIGN.md -o docs/CommerceHub-HLD.docx`