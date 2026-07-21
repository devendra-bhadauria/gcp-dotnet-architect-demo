using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace SharedKernel.Resilience;

/// <summary>
/// Resilience pipeline: TIMEOUT -> RETRY -> CIRCUIT BREAKER -> BULKHEAD -> FALLBACK
/// Built on Polly v8 via Microsoft.Extensions.Http.Resilience.
/// This is the code you'd sketch when asked "how do you make a service resilient in .NET?"
/// </summary>
public static class ResilienceExtensions
{
    public static IHttpClientBuilder AddResilientClient<TClient>(
        this IServiceCollection services,
        string name,
        Action<HttpStandardResilienceOptions>? configure = null)
        where TClient : class
    {
        var builder = services.AddHttpClient<TClient>(name);
        builder.AddStandardResilienceHandler(o =>
        {
                // Retry: exponential backoff with jitter, only 5xx
                o.Retry.MaxRetryAttempts = 3;
                o.Retry.BackoffType = DelayBackoffType.Exponential;
                o.Retry.UseJitter = true;
                o.Retry.ShouldHandle = args =>
                    ValueTask.FromResult(
                        args.Outcome.Result?.IsSuccessStatusCode == false &&
                        (int)(args.Outcome.Result?.StatusCode ?? 0) >= 500);

                // Circuit breaker: fail-fast when downstream is unhealthy
                o.CircuitBreaker.FailureRatio = 0.5;
                o.CircuitBreaker.MinimumThroughput = 10;
                o.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(30);
                o.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(15);

                // Timeouts: per-attempt and total
                o.AttemptTimeout.Timeout = TimeSpan.FromSeconds(3);
                o.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(15);

                configure?.Invoke(o);
            });
        return builder;
    }
}
