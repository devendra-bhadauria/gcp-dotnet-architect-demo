namespace SharedKernel.Resilience;

/// <summary>
/// Circuit breaker states - the diagram you'd draw on a whiteboard.
///
/// CLOSED --[failure ratio exceeded]--> OPEN --[timer expires]--> HALF-OPEN
///   ^                                                              |
///   +---[success >= threshold]---------------------------------------+
///   |                                                              |
///   +---[failure]--- OPEN <------------------------------------------+
///
/// Tuning numbers (say these, not "some threshold"):
///   - Failure ratio: 0.5 over 30s sliding window
///   - Minimum throughput: 10 requests (don't trip on 1 error at low volume)
///   - Break duration: 15-30s
///   - Half-open probe: 1 request; success closes, failure re-opens
///   - Trip on latency, not just errors (p99=2s is broken even if returning 200)
/// </summary>
public enum CircuitBreakerState
{
    /// <summary>Normal operation. Requests flow through. Failures are counted.</summary>
    Closed,

    /// <summary>Failure threshold exceeded. All requests fail-fast. Timer running.</summary>
    Open,

    /// <summary>Timer expired. One probe request allowed. Success closes, failure re-opens.</summary>
    HalfOpen
}
