using LauncherHero.Pro.Shared.Common;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.Login;

public sealed record LoginUserQuery(
    string  Email,
    string  Password,
    string  IpAddress,
    string? DeviceId,
    string  DeviceName,
    string  UserAgent) : IRequest<Result<LoginUserResponse>>;

public sealed record LoginUserResponse
{
    public string?   AccessToken          { get; init; }
    public string?   RefreshToken         { get; init; }
    public DateTime? AccessTokenExpiresAt { get; init; }
    public string?   MfaToken             { get; init; }
    public bool      MfaRequired          { get; init; }

    public static LoginUserResponse Authenticated(
        string accessToken, string refreshToken, DateTime expiresAt) => new()
    {
        AccessToken          = accessToken,
        RefreshToken         = refreshToken,
        AccessTokenExpiresAt = expiresAt,
        MfaRequired          = false
    };

    public static LoginUserResponse PendingMfa(string mfaToken) => new()
    {
        MfaToken    = mfaToken,
        MfaRequired = true
    };
}
