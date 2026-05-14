using System.Text.Json;
using LauncherHero.Pro.Shared.Caching;
using Microsoft.Extensions.Caching.Distributed;
using StackExchange.Redis;

namespace LauncherHero.Pro.Shared.Infrastructure.Caching;

internal sealed class RedisCacheService(
    IDistributedCache cache,
    IConnectionMultiplexer multiplexer) : ICacheService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public async Task<T?> GetAsync<T>(string key, CancellationToken ct = default)
    {
        var bytes = await cache.GetAsync(key, ct);
        return bytes is null ? default : JsonSerializer.Deserialize<T>(bytes, JsonOptions);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken ct = default)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value, JsonOptions);
        var options = new DistributedCacheEntryOptions();
        if (expiry.HasValue)
            options.AbsoluteExpirationRelativeToNow = expiry;
        await cache.SetAsync(key, bytes, options, ct);
    }

    public Task RemoveAsync(string key, CancellationToken ct = default)
        => cache.RemoveAsync(key, ct);

    public async Task<bool> AnyAsync(string key, CancellationToken ct = default)
        => await multiplexer.GetDatabase().KeyExistsAsync(key);
}
