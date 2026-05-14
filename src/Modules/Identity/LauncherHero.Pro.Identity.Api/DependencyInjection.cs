using LauncherHero.Pro.Identity.Api.Endpoints;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace LauncherHero.Pro.Identity.Api;

public static class DependencyInjection
{
    public static IEndpointRouteBuilder MapIdentityModule(this IEndpointRouteBuilder app)
    {
        app.MapAuthEndpoints();
        app.MapMfaEndpoints();
        app.MapSessionEndpoints();
        return app;
    }
}
