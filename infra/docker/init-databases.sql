-- Initialize databases for local development
-- In production, each service has its own Cloud SQL instance or database

CREATE DATABASE payments;
CREATE DATABASE inventory;

-- Enable Row-Level Security on orders database
\c orders;

-- Outbox table (shared pattern across services)
CREATE TABLE IF NOT EXISTS outbox (
    id           BIGSERIAL PRIMARY KEY,
    aggregate    TEXT NOT NULL,
    event_type   TEXT NOT NULL,
    payload      JSONB NOT NULL,
    headers      JSONB NOT NULL DEFAULT '{}',
    created_at   TIMESTAMPTZ NOT NULL DEFAULT now(),
    published_at TIMESTAMPTZ
);
CREATE INDEX ix_outbox_unpublished ON outbox (id) WHERE published_at IS NULL;

-- Processed messages for idempotency
CREATE TABLE IF NOT EXISTS processed_messages (
    idempotency_key TEXT PRIMARY KEY,
    processed_at    TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Row-Level Security example (for multi-tenancy)
-- In production, apply to all tenant-scoped tables
ALTER TABLE outbox ENABLE ROW LEVEL SECURITY;

-- Example RLS policy (application sets current_setting('app.tenant_id'))
-- CREATE POLICY tenant_isolation ON orders
--     USING (tenant_id = current_setting('app.tenant_id'));
