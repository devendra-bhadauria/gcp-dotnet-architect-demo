# ADR-005: Multi-Tenancy with Row-Level Security

## Status
Accepted

## Context
The platform serves multiple tenants. One tenant-data leak is a company-ending event.

## Decision
Hybrid tenancy model:
- **Standard tier**: Pooled (shared schema) with row-level security
- **Regulated tier**: Siloed schemas per tenant

## Implementation

### Application Layer
- `TenantMiddleware` extracts `tenant_id` from JWT claims or `X-Tenant-Id` header
- EF Core global query filters on all `ITenantEntity` implementations — impossible to forget
- `TenantContext` is scoped per request

### Database Layer
- All tenant-scoped tables include `tenant_id` column
- PostgreSQL Row-Level Security policies as defense in depth:
  ```sql
  ALTER TABLE orders ENABLE ROW LEVEL SECURITY;
  CREATE POLICY tenant_isolation ON orders
      USING (tenant_id = current_setting('app.tenant_id'));
  ```

### API Layer
- Per-tenant quota at Apigee via API products (monetization story)
- Tenant-aware JWT validation at both gateway and services (defense in depth)

## Consequences
- Every query is automatically filtered — defense in depth at two layers
- Noisy-neighbor risk in pooled model — mitigate with per-tenant rate limits
- Migration path from pooled to siloed as tenants grow
