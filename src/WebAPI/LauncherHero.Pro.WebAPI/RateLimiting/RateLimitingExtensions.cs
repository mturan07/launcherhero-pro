using System.Security.Claims;
using System.Threading.RateLimiting;
using LauncherHero.Pro.Shared.Infrastructure.RateLimiting;
using LauncherHero.Pro.Shared.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using StackExchange.Redis;

namespace LauncherHero.Pro.WebAPI.RateLimiting;

public static class RateLimitingExtensions
{
    private static readonly Dictionary<string, (string Section, int DefaultLimit, int DefaultWindow)> RedisAuthPolicies = new()
    {
        [RateLimitingPolicies.Login]    = ("RateLimiting:Login",    5,  60),
        [RateLimitingPolicies.Register] = ("RateLimiting:Register", 3, 300),
        [RateLimitingPolicies.Refresh]  = ("RateLimiting:Refresh",  10, 60),
    };

    public static IServiceCollection AddRedisRateLimiting(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var globalLimit  = configuration.GetValue("RateLimiting:Global:PermitLimit",  100);
        var globalWindow = configuration.GetValue("RateLimiting:Global:WindowSeconds", 1);

        var userTokenLimit      = configuration.GetValue("RateLimiting:User:TokenLimit",                20);
        var userTokensPerPeriod = configuration.GetValue("RateLimiting:User:TokensPerPeriod",           5);
        var userReplenishment   = configuration.GetValue("RateLimiting:User:ReplenishmentPeriodSeconds", 10);

        services.AddRateLimiter(opts =>
        {
            opts.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            opts.OnRejected = async (ctx, ct) =>
            {
                ctx.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                ctx.HttpContext.Response.ContentType = "application/problem+json";

                if (ctx.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    ctx.HttpContext.Response.Headers.RetryAfter =
                        ((TimeSpan)retryAfter).TotalSeconds.ToString("0");

                await ctx.HttpContext.Response.WriteAsync(
                    """{"type":"https://tools.ietf.org/html/rfc6585#section-4","title":"Too Many Requests","status":429}""",
                    ct);
            };

            // ── Global: FixedWindow 100 req/sec per IP ───────────────────────────
            opts.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
            {
                var ip = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetFixedWindowLimiter(
                    $"global:{ip}",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit              = globalLimit,
                        Window                   = TimeSpan.FromSeconds(globalWindow),
                        QueueProcessingOrder     = QueueProcessingOrder.OldestFirst,
                        QueueLimit               = 0
                    });
            });

            // ── User: TokenBucket per authenticated userId ───────────────────────
            opts.AddPolicy(RateLimitingPolicies.User, ctx =>
            {
                var userId = ctx.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                if (userId is null)
                    return RateLimitPartition.GetNoLimiter<string>("anonymous");

                return RateLimitPartition.GetTokenBucketLimiter(
                    $"user:{userId}",
                    _ => new TokenBucketRateLimiterOptions
                    {
                        TokenLimit              = userTokenLimit,
                        TokensPerPeriod         = userTokensPerPeriod,
                        ReplenishmentPeriod     = TimeSpan.FromSeconds(userReplenishment),
                        AutoReplenishment       = true,
                        QueueProcessingOrder    = QueueProcessingOrder.OldestFirst,
                        QueueLimit              = 0
                    });
            });

            // ── Auth endpoints: Redis-backed FixedWindow per IP ──────────────────
            foreach (var (policyName, (section, defaultLimit, defaultWindow)) in RedisAuthPolicies)
            {
                var limit  = configuration.GetValue($"{section}:PermitLimit",  defaultLimit);
                var window = configuration.GetValue($"{section}:WindowSeconds", defaultWindow);
                var capturedPolicy = policyName;

                opts.AddPolicy(policyName, ctx =>
                {
                    var redis = ctx.RequestServices.GetRequiredService<IConnectionMultiplexer>();
                    var ip    = ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

                    return RateLimitPartition.Get(
                        ip,
                        _ => RedisPartitionedRateLimiter.Create(redis, capturedPolicy, ip, limit, window));
                });
            }
        });

        return services;
    }
}
