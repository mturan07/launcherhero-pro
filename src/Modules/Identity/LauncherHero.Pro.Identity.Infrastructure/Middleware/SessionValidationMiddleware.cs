using LauncherHero.Pro.Identity.Domain.Repositories;
using LauncherHero.Pro.Shared.Caching;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace LauncherHero.Pro.Identity.Infrastructure.Middleware;

/// <summary>
/// Validates that the session embedded in the JWT's "session_id" claim
/// has not been revoked. Checks Redis first for O(1) lookup; falls back to
/// the database on cache miss and writes the result back to Redis.
/// </summary>
public sealed class SessionValidationMiddleware(
    RequestDelegate next,
    IServiceScopeFactory scopeFactory)
{
    private const string SessionIdClaim = "session_id";
    private const string RevokedCacheValue = "false";

    public async Task InvokeAsync(HttpContext context)
    {
        if (!IsAuthenticatedWithSession(context, out var sessionId))
        {
            await next(context);
            return;
        }

        var isValid = await IsSessionValidAsync(sessionId, context.RequestAborted);

        if (!isValid)
        {
            context.Response.StatusCode  = StatusCodes.Status401Unauthorized;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsync(
                """{"type":"https://tools.ietf.org/html/rfc7235#section-3.1","title":"Session revoked","status":401}""",
                context.RequestAborted);
            return;
        }

        await next(context);
    }

    private static bool IsAuthenticatedWithSession(HttpContext context, out Guid sessionId)
    {
        sessionId = Guid.Empty;

        if (!(context.User.Identity?.IsAuthenticated ?? false))
            return false;

        var claim = context.User.FindFirst(SessionIdClaim)?.Value;
        return claim is not null && Guid.TryParse(claim, out sessionId);
    }

    private async Task<bool> IsSessionValidAsync(Guid sessionId, CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var cache = scope.ServiceProvider.GetRequiredService<ICacheService>();

        var cacheKey = $"pro:session:valid:{sessionId}";

        // Fast path: explicit revoked flag in Redis
        var cached = await cache.GetAsync<bool?>(cacheKey, ct);
        if (cached.HasValue)
            return cached.Value;

        // Slow path: DB lookup
        var repo    = scope.ServiceProvider.GetRequiredService<IUserSessionRepository>();
        var session = await repo.GetByIdAsync(sessionId, ct);
        var isValid = session is { IsRevoked: false };

        // Cache the result — valid for 20 min (matching access token lifetime + buffer);
        // revoked for 7 days to block stale access tokens that haven't yet expired.
        var ttl = isValid ? TimeSpan.FromMinutes(20) : TimeSpan.FromDays(7);
        await cache.SetAsync(cacheKey, isValid, ttl, ct);

        return isValid;
    }
}
