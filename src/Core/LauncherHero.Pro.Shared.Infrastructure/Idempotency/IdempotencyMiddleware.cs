using System.Security.Claims;
using LauncherHero.Pro.Shared.Attributes;
using Microsoft.AspNetCore.Http;

namespace LauncherHero.Pro.Shared.Infrastructure.Idempotency;

public sealed class IdempotencyMiddleware(RequestDelegate next)
{
    private const string IdempotencyKeyHeader = "X-Idempotency-Key";

    public async Task InvokeAsync(HttpContext context, IIdempotencyStore store)
    {
        var endpoint = context.GetEndpoint();
        var attribute = endpoint?.Metadata.GetMetadata<IdempotentAttribute>();

        if (attribute is null || !HttpMethods.IsPost(context.Request.Method))
        {
            await next(context);
            return;
        }

        if (context.Request.ContentType is { } ct &&
            ct.StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase))
        {
            await next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(IdempotencyKeyHeader, out var keyValues) ||
            string.IsNullOrWhiteSpace(keyValues))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(
                """{"error":"X-Idempotency-Key header is required."}""");
            return;
        }

        var idempotencyKey = keyValues.ToString();

        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return;
        }

        var lockAcquired = await store.AcquireLockAsync(userId, idempotencyKey);
        if (!lockAcquired)
        {
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(
                """{"error":"Request is already being processed."}""");
            return;
        }

        try
        {
            var cached = await store.GetResponseAsync(userId, idempotencyKey);
            if (cached is not null)
            {
                context.Response.StatusCode = cached.StatusCode;
                context.Response.ContentType = cached.ContentType;
                await context.Response.WriteAsync(cached.Body);
                return;
            }

            var originalBody = context.Response.Body;
            using var ms = new MemoryStream();
            context.Response.Body = ms;

            try
            {
                await next(context);

                ms.Seek(0, SeekOrigin.Begin);
                var body = await new StreamReader(ms).ReadToEndAsync();

                var statusCode = context.Response.StatusCode;
                var contentType = context.Response.ContentType ?? string.Empty;

                if (statusCode >= 200 && statusCode < 300 &&
                    contentType.StartsWith("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    await store.SaveResponseAsync(
                        userId,
                        idempotencyKey,
                        new CachedIdempotencyResponse(statusCode, contentType, body),
                        TimeSpan.FromMinutes(attribute.CacheTimeInMinutes));
                }

                ms.Seek(0, SeekOrigin.Begin);
                await ms.CopyToAsync(originalBody);
            }
            finally
            {
                context.Response.Body = originalBody;
            }
        }
        finally
        {
            await store.ReleaseLockAsync(userId, idempotencyKey);
        }
    }
}
