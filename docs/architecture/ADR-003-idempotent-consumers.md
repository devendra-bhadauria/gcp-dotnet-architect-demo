# ADR-003: Idempotent Consumers

## Status
Accepted

## Context
Pub/Sub delivers at-least-once. Combined with the outbox relay (ADR-002), consumers may receive the same message multiple times. Duplicate payment processing is a business-critical failure.

## Decision
All event consumers must be idempotent using one of two mechanisms:

1. **Natural idempotency**: Operation is an upsert keyed on a business identifier (same event twice = same end state)
2. **Idempotency table**: Write `idempotency_key` into a `processed_messages` table in the SAME transaction as the business effect; skip on unique constraint violation

## Implementation
- `IdempotentConsumer<TDbContext>` base class in SharedKernel
- `ProcessedMessage` entity with `IdempotencyKey` as primary key
- On duplicate: catch `DbUpdateException` with unique violation, ack the message, log as skip
- Idempotency key flows: client -> API (Idempotency-Key header) -> Pub/Sub message attribute -> consumer

## Consequences
- Every consumer handles duplicates safely
- processed_messages table grows — periodic cleanup of entries older than the Pub/Sub retention window
- Slightly more complex consumer code, but eliminates an entire class of production bugs
