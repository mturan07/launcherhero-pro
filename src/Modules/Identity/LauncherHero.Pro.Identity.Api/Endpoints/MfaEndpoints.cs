using LauncherHero.Pro.Identity.Application.Features.Login;
using LauncherHero.Pro.Identity.Application.Features.Mfa;
using LauncherHero.Pro.Shared.Common;
using LauncherHero.Pro.Shared.Security;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace LauncherHero.Pro.Identity.Api.Endpoints;

public static class MfaEndpoints
{
    public static void MapMfaEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identity/auth/mfa").WithTags("MFA");

        group.MapGet("/setup", SetupMfaAsync)
            .WithName("SetupMfa")
            .Produces<MfaSetupResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization(AppPolicies.RequireUser);

        group.MapPost("/confirm", ConfirmMfaAsync)
            .WithName("ConfirmMfa")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireAuthorization(AppPolicies.RequireUser);

        group.MapPost("/verify", VerifyMfaAsync)
            .WithName("VerifyMfa")
            .Produces<LoginUserResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
    }

    private static async Task<IResult> SetupMfaAsync(
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(new SetupMfaQuery(), ct);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : MapError(result.Error);
    }

    private static async Task<IResult> ConfirmMfaAsync(
        ConfirmMfaRequest request,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(new ConfirmMfaCommand(request.Code), ct);
        return result.IsSuccess
            ? Results.NoContent()
            : MapError(result.Error);
    }

    private static async Task<IResult> VerifyMfaAsync(
        VerifyMfaRequest request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var ipAddress  = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent  = httpContext.Request.Headers.UserAgent.ToString();
        var deviceId   = httpContext.Request.Headers["X-Device-ID"].FirstOrDefault();
        var deviceName = httpContext.Request.Headers["X-Device-Name"].FirstOrDefault()
                         ?? ParseDeviceName(userAgent);

        var command = new VerifyMfaCommand(request.MfaToken, request.Code, ipAddress,
            deviceId, deviceName, userAgent);
        var result = await sender.Send(command, ct);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : MapError(result.Error);
    }

    private static string ParseDeviceName(string userAgent)
    {
        if (string.IsNullOrEmpty(userAgent)) return "Unknown Device";
        if (userAgent.Contains("iPhone"))   return "iPhone";
        if (userAgent.Contains("iPad"))     return "iPad";
        if (userAgent.Contains("Android"))  return "Android Device";
        if (userAgent.Contains("Windows"))  return "Windows PC";
        if (userAgent.Contains("Mac"))      return "Mac";
        if (userAgent.Contains("Linux"))    return "Linux PC";
        return "Unknown Device";
    }

    private static IResult MapError(Error error) => error switch
    {
        { Type: ErrorType.NotFound }     => Results.NotFound(new { error.Code, error.Description }),
        { Type: ErrorType.Conflict }     => Results.Conflict(new { error.Code, error.Description }),
        { Type: ErrorType.Unauthorized } => Results.Unauthorized(),
        { Type: ErrorType.Validation }   => Results.BadRequest(new { error.Code, error.Description }),
        _                                => Results.Problem(error.Description, statusCode: StatusCodes.Status500InternalServerError)
    };
}

public sealed record ConfirmMfaRequest(string Code);
public sealed record VerifyMfaRequest(string MfaToken, string Code);
