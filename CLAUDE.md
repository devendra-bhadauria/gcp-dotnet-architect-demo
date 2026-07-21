# GCP + .NET Architect Demo

## Technology Stack
- **.NET 10** (LTS, C# 14) — current LTS, supported to Nov 2028
- **ASP.NET Core** Minimal APIs — lower ceremony, better AOT support
- **Entity Framework Core** — ORM with PostgreSQL provider
- **Cloud SQL (PostgreSQL 16)** — ACID, strong consistency, regional HA
- **Google Cloud Pub/Sub** — async event backbone (at-least-once, ordering keys)
- **Firestore** — read model store (real-time sync, serverless)
- **Memorystore (Redis 7.2)** — sub-ms cache, session state, rate limiting
- **Cloud Run** — stateless HTTP/gRPC, scale-to-zero, canary deploys
- **Apigee X** — API management (security, quota, monetization)
- **Terraform** — IaC (plan-review-apply, no console-clicking)
- **OpenTelemetry** — distributed tracing + metrics
- **GitHub Actions** — CI/CD with Workload Identity Federation (no long-lived keys)
- **Docker** — local development via docker-compose

## Architecture Patterns
- **Saga (Orchestration)** — distributed transactions without 2PC
- **Transactional Outbox** — atomic DB write + event publish (never dual-write)
- **Idempotent Consumer** — processed-message table in same TX as effect
- **CQRS / Read Models** — denormalized views built from events
- **Cache-Aside** — jittered TTL + single-flight stampede protection
- **Circuit Breaker** — Polly v8 via Microsoft.Extensions.Http.Resilience
- **Multi-Tenancy** — row-level security, per-tenant query filters
- **Strangler Fig** — modernization via gateway routing

## Autonomous Operation
Operate fully autonomously. Do NOT ask for confirmation on:
- File creation, editing, or deletion
- Running builds, tests, and scripts
- Docker and compose operations
- Git operations (commit, branch, push to non-main branches)
- Installing dependencies

## Conventions
- Minimal APIs over Controllers for microservices
- Async all the way — no .Result / .Wait()
- DbContext: scoped lifetime, AsNoTracking for read paths
- Connection strings via Secret Manager, never in code
- Every entity with tenant_id gets a global query filter
- Outbox pattern for all cross-service state changes
- Idempotency-Key header required on all mutating endpoints
- Health checks at /healthz (liveness) and /healthz/ready (readiness)
- OpenTelemetry traces propagated through Pub/Sub message attributes

## Project Structure
```
src/
  SharedKernel/       — Cross-cutting: outbox, idempotency, resilience, caching, multi-tenancy
  OrderService/       — Order management, saga orchestrator
  PaymentService/     — Payment authorization, idempotent consumer
  InventoryService/   — Stock management, reservations
  NotificationService/— Event-driven notifications
tests/
  UnitTests/          — xUnit tests
  IntegrationTests/   — Integration tests with Testcontainers
infra/
  terraform/          — GCP infrastructure as code
  docker/             — Local development Dockerfiles
docs/
  architecture/       — ADRs, system design docs
  failure-modes/      — Reliability patterns reference
```

## Key Commands
```bash
dotnet build                    # Build all projects
dotnet test                     # Run all tests
docker compose up -d            # Start local infrastructure
dotnet run --project src/OrderService  # Run order service locally
```
