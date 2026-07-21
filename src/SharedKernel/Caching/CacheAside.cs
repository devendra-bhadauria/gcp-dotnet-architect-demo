using System.Collections.Concurrent;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;

namespace SharedKernel.Caching;

/// <summary>
/// Cache-aside with single-flight (stampede protection) and jittered TTL.
/// Only one caller refreshes on miss; others wait on the same semaphore.
/// </summary>
public sealed class CacheAside(IDistributedCache cache)
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();
    private static readonly Random _jitter = new();

    public async Task<T?> GetOrSetAsync<T>(
        string key,
        Func<Task<T?>> factory,
        TimeSpan baseTtl,
        CancellationToken ct = default) where T : class
    {
        var cached = await cache.GetStringAsync(key, ct);
        if (cached is not null)
            return JsonSerializer.Deserialize<T>(cached);

        var semaphore = _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(ct);
        try
        {
            cached = await cache.GetStringAsync(key, ct);
            if (cached is not null)
                return JsonSerializer.Deserialize<T>(cached);

            var value = await factory();
            if (value is null) return null;

            var jitteredTtl = baseTtl + TimeSpan.FromSeconds(_jitter.Next(0, 60));

            await cache.SetStringAsync(key, JsonSerializer.Serialize(value),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = jitteredTtl }, ct);

            return value;
        }
        finally
        {
            semaphore.Release();
        }
    }

    public async Task InvalidateAsync(string key, CancellationToken ct = default)
    {
        await cache.RemoveAsync(key, ct);
    }
}
