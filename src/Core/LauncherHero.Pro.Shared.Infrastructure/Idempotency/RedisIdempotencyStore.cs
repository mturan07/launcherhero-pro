using System.Text.Json;
using StackExchange.Redis;

namespace LauncherHero.Pro.Shared.Infrastructure.Idempotency;

public sealed class RedisIdempotencyStore : IIdempotencyStore
{
    private readonly IDatabase _db;
    private static readonly TimeSpan LockTtl = TimeSpan.FromSeconds(30);

    public RedisIdempotencyStore(IConnectionMultiplexer redis)
    {
        _db = redis.GetDatabase();
    }

    private static string LockKey(string userId, string key) =>
        $"pro:idempotency:lock:{userId}:{key}";

    private static string ResultKey(string userId, string key) =>
        $"pro:idempotency:result:{userId}:{key}";

    public async Task<bool> AcquireLockAsync(string userId, string key, CancellationToken ct = default)
    {
        return await _db.StringSetAsync(LockKey(userId, key), "1", LockTtl, When.NotExists);
    }

    public async Task ReleaseLockAsync(string userId, string key, CancellationToken ct = default)
    {
        await _db.KeyDeleteAsync(LockKey(userId, key));
    }

    public async Task<CachedIdempotencyResponse?> GetResponseAsync(string userId, string key, CancellationToken ct = default)
    {
        var json = await _db.StringGetAsync(ResultKey(userId, key));
        if (json.IsNullOrEmpty)
            return null;

        return JsonSerializer.Deserialize<CachedIdempotencyResponse>(json!);
    }

    public async Task SaveResponseAsync(string userId, string key, CachedIdempotencyResponse response, TimeSpan ttl, CancellationToken ct = default)
    {
        var json = JsonSerializer.Serialize(response);
        await _db.StringSetAsync(ResultKey(userId, key), json, ttl);
    }
}
