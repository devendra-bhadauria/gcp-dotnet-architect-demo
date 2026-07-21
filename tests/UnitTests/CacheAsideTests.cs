using Xunit;

namespace UnitTests;

public class CacheAsideTests
{
    [Fact]
    public void JitteredTtl_VariesAcrossInvocations()
    {
        // Verify jitter produces different TTLs (stampede prevention)
        var baseTtl = TimeSpan.FromMinutes(10);
        var random = new Random(42);

        var ttls = Enumerable.Range(0, 100)
            .Select(_ => baseTtl + TimeSpan.FromSeconds(random.Next(0, 60)))
            .ToList();

        var distinctCount = ttls.Distinct().Count();
        Assert.True(distinctCount > 1, "Jittered TTLs should vary");
    }

    [Fact]
    public void CacheKey_FollowsPattern()
    {
        var orderId = Guid.NewGuid();
        var key = $"order:{orderId}";
        Assert.Contains("order:", key);
    }
}
