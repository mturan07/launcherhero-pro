using LauncherHero.Pro.Shared.Correlation;
using LauncherHero.Pro.Shared.Infrastructure.Middleware;
using Microsoft.AspNetCore.Http;

namespace LauncherHero.Pro.Shared.Infrastructure.Services;

internal sealed class HttpContextCorrelationIdProvider(IHttpContextAccessor accessor) : ICorrelationIdProvider
{
    public string? Get() =>
        accessor.HttpContext?.Items[CorrelationIdMiddleware.ItemKey] as string;
}
