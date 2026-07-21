# ADR-001: Cloud Run as Default Compute

## Status
Accepted

## Context
Need to choose compute platform for .NET microservices on GCP. Options: Cloud Run, GKE (Autopilot), App Engine, Compute Engine.

## Decision
Cloud Run is the default for all stateless HTTP/gRPC services and event consumers.

## Rationale
- Scale-to-zero economics for variable workloads
- Revision-based traffic splitting enables canary deployments (5% -> 25% -> 100%)
- Managed HTTPS, auto-scaling, no cluster management
- Supports sidecars and GPUs (2026)
- Native container support via `dotnet publish /t:PublishContainer`
- Per-request pricing at low-to-moderate scale

## Graduate to GKE When
- Service mesh requirements (Istio/Anthos)
- Stateful workloads (StatefulSets)
- Custom networking or long-lived connections at scale
- Cost crossover at consistently high 24/7 baseline

## Consequences
- Must design services as stateless (session state externalized to Memorystore)
- Cold start latency mitigated by min-instances and Native AOT
- Connection pooling must account for rapid instance scaling
