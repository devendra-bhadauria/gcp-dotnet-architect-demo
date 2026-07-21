# ADR-004: Saga Orchestration for Order Placement

## Status
Accepted

## Context
Placing an order requires coordinating across Orders, Payments, and Inventory services. Each owns its own database. 2PC across microservices couples availability and doesn't survive real networks.

## Decision
Use saga with orchestration for the place-order flow. The OrderService acts as the orchestrator.

## Flow
1. **Create Order** (PENDING) + outbox event `OrderPlaced` — one local transaction
2. **Authorize Payment** — PaymentService consumes `OrderPlaced`, emits `PaymentAuthorized` or `PaymentFailed`
3. **Reserve Inventory** — InventoryService consumes `PaymentAuthorized`, emits `InventoryReserved` or `InventoryReleased`
4. **Confirm Order** — OrderService consumes `InventoryReserved`, updates order to CONFIRMED

## Compensations (LIFO)
- `PaymentFailed` -> Cancel order
- `InventoryReleased` -> Void payment, cancel order
- Any step timeout -> Compensation saga

## Why Orchestration Over Choreography
- Complex compensations need explicit policy
- Flow needs auditability (saga state is queryable)
- Retry policies per step
- Choreography acceptable for simple cross-cutting notifications

## Consequences
- Orchestrator is a coordination point (not a SPOF — stateless, horizontally scalable)
- Eventual consistency is a UX contract: UI shows "processing" status
- Reconciliation jobs catch stragglers
