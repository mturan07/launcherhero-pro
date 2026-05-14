using System.Threading.RateLimiting;
using StackExchange.Redis;

namespace LauncherHero.Pro.Shared.Infrastructure.RateLimiting;

/// <summary>
/// Fixed-window rate limiter backed by Redis.
/// Uses a Lua script to atomically INCR + set TTL on the first request only,
/// so the window is anchored to the first call rather than reset on every call.
/// Fail-open: if Redis is unreachable the request is allowed through.
/// </summary>
public sealed class RedisFixedWindowRateLimiter : RateLimiter
{
    private const string LuaScript = """
        local current = redis.call('INCR', KEYS[1])
        if current == 1 then
            redis.call('EXPIRE', KEYS[1], ARGV[1])
        end
        return current
        """;

    private readonly IConnectionMultiplexer _redis;
    private readonly string _partitionKey;
    private readonly int _permitLimit;
    private readonly int _windowSeconds;

    public RedisFixedWindowRateLimiter(
        IConnectionMultiplexer redis,
        string partitionKey,
        int permitLimit,
        int windowSeconds)
    {
        _redis = redis;
        _partitionKey = partitionKey;
        _permitLimit = permitLimit;
        _windowSeconds = windowSeconds;
    }

    public override TimeSpan? IdleDuration => null;

    public override RateLimiterStatistics? GetStatistics() => null;

    protected override ValueTask<RateLimitLease> AcquireAsyncCore(
        int permitCount,
        CancellationToken cancellationToken)
        => new(AcquireInternalAsync());

    protected override RateLimitLease AttemptAcquireCore(int permitCount)
        => new DeniedLease(_windowSeconds);

    private async Task<RateLimitLease> AcquireInternalAsync()
    {
        try
        {
            var db = _redis.GetDatabase();
            var result = await db.ScriptEvaluateAsync(
                LuaScript,
                new RedisKey[] { _partitionKey },
                new RedisValue[] { _windowSeconds });

            long current = (long)result;
            return current <= _permitLimit
                ? SuccessLease.Instance
                : new DeniedLease(_windowSeconds);
        }
        catch
        {
            // Fail-open: Redis unavailable → allow request
            return SuccessLease.Instance;
        }
    }

    protected override void Dispose(bool disposing) { }

    // ── Lease implementations ────────────────────────────────────────────────

    private sealed class SuccessLease : RateLimitLease
    {
        public static readonly SuccessLease Instance = new();
        public override bool IsAcquired => true;
        public override IEnumerable<string> MetadataNames => [];
        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            metadata = null;
            return false;
        }
        protected override void Dispose(bool disposing) { }
    }

    private sealed class DeniedLease(int windowSeconds) : RateLimitLease
    {
        public override bool IsAcquired => false;
        public override IEnumerable<string> MetadataNames =>
            [MetadataName.RetryAfter.Name];
        public override bool TryGetMetadata(string metadataName, out object? metadata)
        {
            if (metadataName == MetadataName.RetryAfter.Name)
            {
                metadata = TimeSpan.FromSeconds(windowSeconds);
                return true;
            }
            metadata = null;
            return false;
        }
        protected override void Dispose(bool disposing) { }
    }
}
