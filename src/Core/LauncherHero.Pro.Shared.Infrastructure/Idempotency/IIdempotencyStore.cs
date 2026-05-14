namespace LauncherHero.Pro.Shared.Infrastructure.Idempotency;

public interface IIdempotencyStore
{
    Task<CachedIdempotencyResponse?> GetResponseAsync(string userId, string key, CancellationToken ct = default);
    Task SaveResponseAsync(string userId, string key, CachedIdempotencyResponse response, TimeSpan ttl, CancellationToken ct = default);
    Task<bool> AcquireLockAsync(string userId, string key, CancellationToken ct = default);
    Task ReleaseLockAsync(string userId, string key, CancellationToken ct = default);
}
