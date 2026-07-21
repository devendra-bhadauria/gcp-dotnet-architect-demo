# Failure Modes & Reliability Toolkit

## The Resilience Pipeline (order matters)

```
TIMEOUT -> RETRY -> CIRCUIT BREAKER -> BULKHEAD -> FALLBACK
```

1. **Timeout**: Every network call gets a timeout shorter than the caller's timeout (3s attempt, 15s total)
2. **Retry**: Only idempotent operations. Exponential backoff + full jitter, capped by retry budget (3 attempts)
3. **Circuit Breaker**: Fail-fast when downstream is unhealthy (50% failure ratio over 30s, min 10 requests)
4. **Bulkhead**: Isolate the pool so one dependency can't exhaust shared resources
5. **Fallback**: Return cached-or-empty with clear error code — don't take the whole page down

## 10 Named Failure Modes

| Mode | What | Countermeasure |
|------|------|---------------|
| Retry storm | Correlated retries multiply load | Exp backoff + jitter + budget + breaker |
| Thundering herd | Mass simultaneous requests on cold start | Jittered TTL, single-flight, warm pool |
| Cache stampede | Popular key expires, N callers hit DB | Lock-and-refresh, probabilistic early expiry |
| Thread-pool starvation | Sync-over-async blocks pool | Async all the way; no .Result / .Wait() |
| Connection-pool exhaustion | Pool max reached, silent queueing | Size pool per instance x max instances vs DB max |
| Poison message | Message that always throws | Max delivery attempts -> DLQ; alert on DLQ growth |
| Duplicate delivery | At-least-once = same message twice | Idempotency key + processed-message table in same TX |
| Replica lag | Read replica returns stale data | Read-your-writes: sticky-to-primary in bounded window |
| Silent dual-write loss | DB write OK, publish failed | Outbox pattern -- never dual-write |
| Config-driven outage | Bad flag deployed globally | Config as code + review; staged rollout like code |

## Circuit Breaker State Machine

```
         success (>= threshold)
    +--------+     +----------+
    | CLOSED | --> | HALF-OPEN|
    +--------+     +----------+
         |              |
    failure ratio       | failure
    exceeded            v
         |         +--------+
         +-------->| OPEN   |----> (timer expires) --> HALF-OPEN
                   +--------+
```

**Tuning numbers** (say these, not "some threshold"):
- Failure ratio: 0.5 over 30s sliding window
- Minimum throughput: 10 requests (don't trip on 1 error at low volume)
- Break duration: 15-30s
- Half-open probe: 1 request; success closes, failure re-opens
- Trip on latency, not just errors (p99=2s is broken even if returning 200)

## SLI / SLO / Error Budget

- **SLI** = measurable: "fraction of requests returning 2xx within 300ms"
- **SLO** = target: "99.9% over 30 days"
- **Error budget** = 100% - SLO = 0.1% = ~43 min/month

Mechanism: healthy budget -> ship faster; burning budget -> freeze features, invest in reliability.

## Blast Radius Reasoning

- Shared DB across services -> one runaway query kills all callers
- Global flag service on hot path -> SPOF for every product
- One noisy tenant on shared infra -> one customer degrades all
- Deploy to 100% at once -> blast radius = 100%; canary buys a smaller number
- One region -> regional outage = full outage
