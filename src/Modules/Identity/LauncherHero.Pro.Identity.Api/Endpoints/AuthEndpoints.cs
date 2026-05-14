using LauncherHero.Pro.Identity.Application.Features.Login;
using LauncherHero.Pro.Identity.Application.Features.RefreshToken;
using LauncherHero.Pro.Identity.Application.Features.Register;
using LauncherHero.Pro.Shared.Common;
using LauncherHero.Pro.Shared.RateLimiting;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Routing;

namespace LauncherHero.Pro.Identity.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/identity/auth").WithTags("Auth");

        group.MapPost("/register", RegisterAsync)
            .WithName("RegisterUser")
            .Produces<RegisterUserResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesValidationProblem()
            .RequireRateLimiting(RateLimitingPolicies.Register);

        group.MapPost("/login", LoginAsync)
            .WithName("LoginUser")
            .Produces<LoginUserResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesValidationProblem()
            .RequireRateLimiting(RateLimitingPolicies.Login);

        group.MapPost("/refresh", RefreshTokenAsync)
            .WithName("RefreshToken")
            .Produces<RefreshTokenResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .RequireRateLimiting(RateLimitingPolicies.Refresh);
    }

    private static async Task<IResult> RegisterAsync(
        RegisterUserCommand command,
        ISender sender,
        CancellationToken ct)
    {
        var result = await sender.Send(command, ct);
        return result.IsSuccess
            ? Results.Created($"/api/identity/users/{result.Value.UserId}", result.Value)
            : MapError(result.Error);
    }

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var ipAddress  = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent  = httpContext.Request.Headers.UserAgent.ToString();
        var deviceId   = httpContext.Request.Headers["X-Device-ID"].FirstOrDefault();
        var deviceName = httpContext.Request.Headers["X-Device-Name"].FirstOrDefault()
                         ?? ParseDeviceName(userAgent);

        var query = new LoginUserQuery(request.Email, request.Password, ipAddress,
            deviceId, deviceName, userAgent);
        var result = await sender.Send(query, ct);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : MapError(result.Error);
    }

    private static async Task<IResult> RefreshTokenAsync(
        RefreshTokenRequest request,
        ISender sender,
        HttpContext httpContext,
        CancellationToken ct)
    {
        var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var userAgent = httpContext.Request.Headers.UserAgent.ToString();
        var command   = new RefreshTokenCommand(request.Token, ipAddress, userAgent);
        var result    = await sender.Send(command, ct);
        return result.IsSuccess
            ? Results.Ok(result.Value)
            : MapError(result.Error);
    }

    private static string ParseDeviceName(string userAgent)
    {
        if (string.IsNullOrEmpty(userAgent)) return "Unknown Device";
        if (userAgent.Contains("iPhone"))  return "iPhone";
        if (userAgent.Contains("iPad"))    return "iPad";
        if (userAgent.Contains("Android")) return "Android Device";
        if (userAgent.Contains("Windows")) return "Windows PC";
        if (userAgent.Contains("Mac"))     return "Mac";
        if (userAgent.Contains("Linux"))   return "Linux PC";
        return "Unknown Device";
    }

    private static IResult MapError(Error error) => error switch
    {
        ValidationError ve => Results.ValidationProblem(
            ve.Errors
              .GroupBy(f => f.PropertyName)
              .ToDictionary(
                  g => g.Key,
                  g => g.Select(f => f.ErrorMessage).ToArray())),

        { Type: ErrorType.NotFound } => Results.NotFound(new { error.Code, error.Description }),
        { Type: ErrorType.Conflict } => Results.Conflict(new { error.Code, error.Description }),
        { Type: ErrorType.Unauthorized } => Results.Unauthorized(),
        _ => Results.Problem(error.Description, statusCode: StatusCodes.Status500InternalServerError)
    };
}

// Thin request DTOs — keeps IpAddress off the wire
public sealed record LoginRequest(string Email, string Password);
public sealed record RefreshTokenRequest(string Token);
