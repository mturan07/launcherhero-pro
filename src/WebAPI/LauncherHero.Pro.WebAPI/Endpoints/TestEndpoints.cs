using LauncherHero.Pro.Shared.Attributes;
using LauncherHero.Pro.Shared.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace LauncherHero.Pro.WebAPI.Endpoints;

public static class TestEndpoints
{
    public static void MapTestEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/test/idempotent", HandleAsync)
            .WithName("IdempotentTest")
            .WithTags("Test")
            .Produces(StatusCodes.Status200OK)
            .RequireAuthorization(AppPolicies.RequireUser);
    }

    [Idempotent]
    private static IResult HandleAsync()
    {
        return Results.Ok(new
        {
            message = "Idempotency test ok.",
            timestamp = DateTimeOffset.UtcNow
        });
    }
}
