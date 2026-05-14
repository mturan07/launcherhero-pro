using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Http;
using StackExchange.Redis;

namespace LauncherHero.Pro.Shared.Infrastructure.RateLimiting;

/// <summary>
/// Factory that creates a per-IP <see cref="RedisFixedWindowRateLimiter"/>
/// for a named policy, keyed as "rl:{policyName}:{ip}".
/// </summary>
public static class RedisPartitionedRateLimiter
{
    public static RateLimiter Create(
        IConnectionMultiplexer redis,
        string policyName,
        string partitionValue,
        int permitLimit,
        int windowSeconds)
    {
        var key = $"rl:{policyName}:{partitionValue}";
        return new RedisFixedWindowRateLimiter(redis, key, permitLimit, windowSeconds);
    }
}
