# ADR-007: Data Consistency Strategy

## Status
Accepted

## Context
Microservices each own their database. Cross-service data consistency must be handled without 2PC (which couples availability). Different entities have different consistency requirements.

## Decision
Apply consistency models per entity based on business requirements, using PACELC as the decision framework.

## Consistency Spectrum Applied

| Entity | Model | Rationale |
|--------|-------|-----------|
| Order state | Strong (within service) | Cannot oversell, financial correctness |
| Payment authorization | Strong (within service) | Money movement requires ACID |
| Inventory count | Strong (within service) | Oversell prevention |
| Order status (read model) | Eventual | Cross-service view, UX affordance ("processing...") |
| Product catalog reads | Eventual + cache | High read volume, tolerance for staleness |
| Analytics/reporting | Eventual | Batch via BigQuery, no real-time requirement |

## GCP Data Services Through PACELC

| Service | PACELC | Use Case |
|---------|--------|----------|
| Cloud SQL (Postgres) | PC/EL | Orders, Payments, Inventory -- strong within service |
| Spanner | PC/EC | When we need global multi-region writes with strong consistency |
| Firestore | PC/EC (regional) | Read models -- strong by default, good enough |
| Bigtable | AP/EL | Time-series telemetry if needed |
| BigQuery | N/A | Analytics OLAP -- never operational |
| Memorystore | AP/EL | Cache layer -- staleness is the design |

## Implementation Rules

1. **Within a service**: Read Committed isolation (PG default) for most reads; `SELECT FOR UPDATE` for coordinated mutations; Serializable only for money transfers
2. **Across services**: Saga + outbox + idempotent consumers (see ADR-002, 003, 004)
3. **For the writer**: Read-your-writes via sticky-to-primary in bounded window (5s)
4. **For others**: Eventual consistency is a UX contract, not a hidden defect -- UI shows "processing"
5. **Optimistic concurrency**: ETag/rowversion for user-driven mutations (cheaper than pessimistic locks)

## Isolation Level Anomalies to Know

| Level | Prevents | Allows |
|-------|----------|--------|
| Read Committed (PG default) | Dirty reads | Non-repeatable reads, phantoms |
| Repeatable Read (PG = Snapshot) | Dirty + non-repeatable + phantoms | Write skew |
| Serializable | All standard anomalies | Costs performance + abort rate |

## Consequences
- No shared databases between services (each service owns its data)
- Eventual consistency is explicit in the API contract
- Reconciliation jobs catch stragglers and detect drift
- Replica lag is monitored as an SLI
