# ADR-006: Strangler Fig for Legacy Modernization

## Status
Accepted

## Context
Enterprise clients running .NET Framework monoliths face a forcing function: .NET 8 AND .NET 9 both reach end of support on 10 November 2026. This convergence makes modernization a P1 for finance, not just engineering.

## Decision
Use the Strangler Fig pattern via gateway routing for all legacy modernization engagements.

## Phases

### Phase 0: Assess
- Portfolio scan via .NET Upgrade Assistant
- Business-capability map identifying bounded contexts
- Data-coupling analysis (shared DB dependencies)
- Characterization tests + observability on the monolith first -- never strangle blind

### Phase 1: Replatform
- .NET Framework -> .NET 10 (compat gaps addressed)
- Containerize with `dotnet publish /t:PublishContainer`
- Land on Cloud Run (or Compute Engine MIG if Windows containers still needed)
- Cloud SQL migration via Database Migration Service

### Phase 2: Strangler
- Apigee/global LB facade routes by path prefix
- Peel highest-churn or highest-scale capability first
- Anti-corruption layer around legacy DB
- Datastream CDC feeds new services' read models without touching legacy code

### Phase 3: Decompose
- Extract services along proven seams (not speculative boundaries)
- Retire monolith capabilities as services take traffic
- Measure with DORA metrics + cost-per-transaction

## Risk Register (volunteer unprompted)
- **Dual-write hazards**: outbox/CDC, never dual-write
- **Report/warehouse dependencies**: on legacy schema -- migrate consumers in parallel
- **Sticky-session state**: externalize to Memorystore before extracting services
- **Rollback path**: defined per phase, tested before proceeding

## The .NET 10 On-Ramp
"For any .NET client engagement right now, my first offer is a portfolio triage against the November 2026 support cliff. That's a forcing function that makes modernization a P1 for finance, not just engineering -- and a natural on-ramp: upgrade to .NET 10, containerize, land on Cloud Run, then strangle out microservices along proven seams."

## Consequences
- Incremental delivery reduces risk vs big-bang rewrite
- Gateway routing enables A/B comparison of old vs new
- Each phase has a defined rollback path
- Legacy schema dependencies are the long pole -- address earliest
