# ADR-002: Transactional Outbox for Event Publishing

## Status
Accepted

## Context
Services need to write state to their database AND publish events to Pub/Sub atomically. Dual-write (write DB then publish) silently loses events when the publish fails after the DB commit.

## Decision
Never dual-write. All cross-service state changes use the transactional outbox pattern:
1. Write the business entity AND an outbox event in ONE local transaction
2. A background relay reads unpublished outbox events and publishes to Pub/Sub
3. Relay marks events as published after successful publish

## Implementation
- `outbox` table with partial index on `published_at IS NULL`
- `OutboxRelayService` (BackgroundService) polls every 5 seconds
- Events include `idempotency_key`, `trace_id`, `tenant_id` in headers
- Consumers are idempotent (see ADR-003)

## Consequences
- Events are eventually published (5s polling delay)
- Relay must be idempotent (Pub/Sub may receive duplicates)
- Outbox table grows — need cleanup job for published events
- Simpler and more reliable than CDC-based approaches for our scale
