namespace LauncherHero.Pro.Shared.Infrastructure.Idempotency;

public sealed record CachedIdempotencyResponse(int StatusCode, string ContentType, string Body);
