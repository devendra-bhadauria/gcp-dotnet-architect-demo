# GCP + .NET Architect Demo

Production-grade reference architecture demonstrating enterprise patterns on Google Cloud Platform with .NET 10.

## What This Demonstrates

| Pattern | Implementation | Location |
|---------|---------------|----------|
| Saga Orchestration | Place-order flow across 3 services | `src/OrderService/Saga/` |
| Transactional Outbox | Atomic DB write + event publish | `src/SharedKernel/Outbox/` |
| Idempotent Consumer | Processed-message table in same TX | `src/SharedKernel/Idempotency/` |
| Resilience Pipeline | Timeout/Retry/Breaker/Bulkhead/Fallback | `src/SharedKernel/Resilience/` |
| Cache-Aside | Jittered TTL + single-flight stampede protection | `src/SharedKernel/Caching/` |
| Multi-Tenancy | Row-level security + EF Core query filters | `src/SharedKernel/MultiTenancy/` |
| CQRS Read Model | Firestore projections from events | `docs/architecture/system-design.md` |
| Strangler Fig | Gateway-routed modernization | `docs/architecture/` |

## Tech Stack

- **.NET 10** (LTS) / C# 14 / ASP.NET Core Minimal APIs
- **Cloud SQL** (PostgreSQL 16) -- ACID, regional HA
- **Cloud Run** -- stateless services, canary deploys, scale-to-zero
- **Pub/Sub** -- async event backbone (at-least-once, ordering keys)
- **Firestore** -- read model store
- **Memorystore** (Redis 7.2) -- cache, sessions, rate limiting
- **Apigee X** -- API management, per-tenant quota
- **Terraform** -- infrastructure as code
- **OpenTelemetry** -- distributed tracing + metrics
- **GitHub Actions** -- CI/CD with Workload Identity Federation

## Quick Start

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop)
- [Terraform](https://www.terraform.io/downloads) (for GCP deployment)

### Local Development

```bash
# Start infrastructure (Postgres, Redis, Pub/Sub emulator, Jaeger)
docker compose up -d postgres redis pubsub-emulator jaeger

# Run services
dotnet run --project src/OrderService
dotnet run --project src/PaymentService
dotnet run --project src/InventoryService

# Run tests
dotnet test
```

### Create an Order

```bash
curl -X POST http://localhost:8080/api/v1/orders \
  -H "Content-Type: application/json" \
  -H "Idempotency-Key: order-$(uuidgen)" \
  -H "X-Tenant-Id: tenant-1" \
  -d '{
    "customerId": "cust-123",
    "items": [{
      "productId": "prod-1",
      "productName": "Widget",
      "quantity": 2,
      "unitPrice": 29.99
    }]
  }'
```

### Deploy to GCP

```bash
cd infra/terraform
terraform init
terraform plan -var="project_id=your-gcp-project"
terraform apply -var="project_id=your-gcp-project"
```

## Architecture

```
Internet -> [Cloud Armor + LB] -> [Apigee X] -> [Cloud Run Services]
                                                    |    |    |
                                                 Orders Payments Inventory
                                                    |    |    |
                                                 [Cloud SQL PostgreSQL]
                                                    |    |    |
                                                    +--[Pub/Sub]--+
                                                         |
                                                  [Firestore Read Model]
```

## Project Structure

```
src/
  SharedKernel/         Cross-cutting concerns
    Outbox/             Transactional outbox pattern
    Idempotency/        Idempotent consumer base class
    Resilience/         HTTP resilience pipeline (Polly v8)
    Caching/            Cache-aside with stampede protection
    MultiTenancy/       Tenant middleware + RLS filters
    Observability/      OpenTelemetry configuration
  OrderService/         Order management + saga orchestrator
  PaymentService/       Payment authorization
  InventoryService/     Stock management + reservations
tests/
  UnitTests/            xUnit unit tests
  IntegrationTests/     Integration tests with Testcontainers
infra/
  terraform/            GCP infrastructure as code
  docker/               Dockerfiles and local dev config
docs/
  architecture/         ADRs and system design
  failure-modes/        Reliability patterns reference
```

## Architecture Decision Records

- [ADR-001: Cloud Run as Default Compute](docs/architecture/ADR-001-cloud-run-default.md)
- [ADR-002: Transactional Outbox](docs/architecture/ADR-002-transactional-outbox.md)
- [ADR-003: Idempotent Consumers](docs/architecture/ADR-003-idempotent-consumers.md)
- [ADR-004: Saga Orchestration](docs/architecture/ADR-004-saga-orchestration.md)
- [ADR-005: Multi-Tenancy with RLS](docs/architecture/ADR-005-multi-tenancy.md)

## CI/CD Pipeline

```
git push -> GitHub Actions (Workload Identity Federation - no long-lived keys)
  |-- restore/build (.NET 10) -> unit tests -> SAST + dependency scan
  |-- dotnet publish /t:PublishContainer -> Artifact Registry
  |-- image signing + vulnerability scan
  +-- Cloud Deploy: dev -> staging -> prod (canary 5% -> 25% -> 100%)
      -> auto-rollback on SLO burn
```

## Contributors

- [@devendra-bhadauria](https://github.com/devendra-bhadauria) - Project owner, reviewer
- Claude Code (Anthropic) - AI pair programmer, code contributor

## License

MIT
