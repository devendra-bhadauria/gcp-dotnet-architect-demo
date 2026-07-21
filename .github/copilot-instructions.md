This repository uses Claude as an AI code reviewer and contributor.

When reviewing PRs:
- Check for adherence to patterns in CLAUDE.md
- Verify tenant isolation (ITenantEntity, query filters)
- Verify idempotency on mutating endpoints
- Check that outbox pattern is used for cross-service events (never dual-write)
- Verify async all the way (no .Result / .Wait())
- Check OpenTelemetry instrumentation
