# Contributing

## Workflow

1. Create a feature branch from `main`: `git checkout -b feature/your-feature`
2. Make changes, ensure `dotnet build` succeeds and `dotnet test` passes
3. Push to your branch and create a PR against `main`
4. PRs require review from @devendra-bhadauria (CODEOWNERS)
5. CI pipeline runs automatically on PR

## Branch Naming

- `feature/` - new features or patterns
- `fix/` - bug fixes
- `docs/` - documentation only
- `infra/` - infrastructure changes

## Commit Messages

Follow conventional commits:
```
type(scope): description

Co-Authored-By: Claude Opus 4.6 <noreply@anthropic.com>
```

## Code Standards

- .NET 10 / C# 14
- Async all the way -- no `.Result` / `.Wait()`
- Every tenant-scoped entity implements `ITenantEntity`
- Every mutating API requires `Idempotency-Key` header
- Every cross-service state change uses transactional outbox
- Health checks at `/healthz` (liveness) and `/healthz/ready` (readiness)
- OpenTelemetry traces on all HTTP and DB calls

## Contributors

| Role | Who | Responsibilities |
|------|-----|-----------------|
| Owner/Reviewer | @devendra-bhadauria | Architecture decisions, PR approvals, code review |
| AI Contributor | Claude Code (Anthropic) | Implementation, tests, documentation, PR creation |

## PR Review Checklist

- [ ] Build succeeds (`dotnet build`)
- [ ] Tests pass (`dotnet test`)
- [ ] No secrets in code (connection strings via env/Secret Manager)
- [ ] Tenant isolation enforced (query filter or RLS)
- [ ] Idempotency key handled on mutations
- [ ] ADR written for architectural decisions
- [ ] OpenTelemetry instrumentation present
