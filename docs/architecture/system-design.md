# System Design: Enterprise Order Management on GCP

## Architecture Overview

```
                    Internet
                       |
              [Cloud Armor + LB]
                       |
                   [Apigee X]
                  /    |    \
            [Order] [Payment] [Inventory]
            Service  Service   Service
              |        |         |
           [Cloud SQL PostgreSQL]  (each owns its DB)
              |        |         |
              +---[Pub/Sub]------+
                       |
              [Firestore Read Model]
                       |
                   [SPA / BFF]
```

## Non-Functional Requirements
- p95 < 500ms for order-status reads
- 99.95% availability
- 100 orders/sec peak
- Strong consistency within a service, eventual across
- Multi-region posture: RTO 15 min, RPO 1 min

## Data Flow: Place Order

1. Client sends `POST /api/v1/orders` with `Idempotency-Key` header
2. Apigee validates JWT, enforces rate limit, routes to OrderService
3. OrderService creates order (PENDING) + outbox event in ONE transaction
4. Outbox relay publishes `OrderPlaced` to Pub/Sub
5. PaymentService consumes idempotently, calls provider with same idempotency key
6. PaymentService emits `PaymentAuthorized` or `PaymentFailed`
7. InventoryService consumes `PaymentAuthorized`, reserves stock
8. OrderService consumes `InventoryReserved`, confirms order
9. Read model builder updates Firestore for real-time UI

## Failure Modes & Countermeasures

| Failure | Countermeasure |
|---------|---------------|
| Payment provider slow | Timeout 3s, circuit breaker (50% failure / 30s window), fallback to queue |
| Duplicate Pub/Sub delivery | Idempotency table in same TX as effect |
| Cache stampede on order status | Single-flight + jittered TTL |
| Connection pool exhaustion | Size per instance x max instances vs DB max; PgBouncer at scale |
| Poison message | Max 5 delivery attempts -> DLQ; alert on DLQ growth |
| Config-driven outage | Feature flags via staged rollout, kill switches |

## Observability
- OpenTelemetry traces stitched through Pub/Sub via message-attribute trace context
- SLIs: request latency (p50/p95/p99), error rate, Pub/Sub age of oldest unacked message
- SLO: 99.9% of requests < 300ms over 30 days = 43 min/month error budget

## Deployment
- Cloud Run revisions with traffic split: 5% -> 25% -> 100%
- Auto-rollback on SLO burn via Cloud Monitoring alerting
- `dotnet publish /t:PublishContainer` — no Dockerfile in production pipeline
- Binary Authorization: only signed images from Artifact Registry
