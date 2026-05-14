using LauncherHero.Pro.Identity.Application.Features.Sessions;
using LauncherHero.Pro.Shared.Common;
using LauncherHero.Pro.Shared.Security;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace LauncherHero.Pro.Identity.Api.Endpoints;

public static class SessionEndpoints
{
    public static void MapSessionEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app
            .MapGroup("/api/identity/sessions")
            .WithTags("Sessions")
            .RequireAuthorization(AppPolicies.RequireUser);

        group.MapGet("/", GetSessionsAsync)
            .WithName("GetActiveSessions")
            .Produces<List<ActiveSessionDto>>();

        group.MapDelete("/{id:guid}", RevokeSessionAsync)
            .WithName("RevokeSession")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/terminate-all", TerminateAllAsync)
            .WithName("TerminateAllSessions")
            .Produces(StatusCodes.Status204NoContent);
    }

    private static async Task<IResult> GetSessionsAsync(ISender sender, CancellationToken ct)
    {
        var result = await sender.Send(new GetActiveSessionsQuery(), ct);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : MapError(result.Error);
    }

    private static async Task<IResult> RevokeSessionAsync(
        Guid id, ISender sender, CancellationToken ct)
    {
        var result = await sender.Send(new RevokeSessionCommand(id), ct);
        return result.IsSuccess
            ? Results.NoContent()
            : MapError(result.Error);
    }

    private static async Task<IResult> TerminateAllAsync(ISender sender, CancellationToken ct)
    {
        var result = await sender.Send(new TerminateAllSessionsCommand(), ct);
        return result.IsSuccess
            ? Results.NoContent()
            : MapError(result.Error);
    }

    private static IResult MapError(Error error) => error switch
    {
        ValidationError ve => Results.ValidationProblem(
            ve.Errors
              .GroupBy(f => f.PropertyName)
              .ToDictionary(
                  g => g.Key,
                  g => g.Select(f => f.ErrorMessage).ToArray())),
        { Type: ErrorType.NotFound }     => Results.NotFound(new { error.Code, error.Description }),
        { Type: ErrorType.Conflict }     => Results.Conflict(new { error.Code, error.Description }),
        { Type: ErrorType.Unauthorized } => Results.Unauthorized(),
        _ => Results.Problem(error.Description,
                 statusCode: StatusCodes.Status500InternalServerError)
    };
}
