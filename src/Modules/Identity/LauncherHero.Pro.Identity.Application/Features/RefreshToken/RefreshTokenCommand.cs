using LauncherHero.Pro.Shared.Common;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.RefreshToken;

public sealed record RefreshTokenCommand(
    string Token,
    string IpAddress,
    string UserAgent) : IRequest<Result<RefreshTokenResponse>>;

public sealed record RefreshTokenResponse(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpiresAt);
