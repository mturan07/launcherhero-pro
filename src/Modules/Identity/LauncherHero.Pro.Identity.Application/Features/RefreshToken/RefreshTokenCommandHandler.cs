using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using LauncherHero.Pro.Identity.Domain.Repositories;
using LauncherHero.Pro.Shared.Common;
using MediatR;

namespace LauncherHero.Pro.Identity.Application.Features.RefreshToken;

internal sealed class RefreshTokenCommandHandler(
    IRefreshTokenRepository refreshTokenRepository,
    IUserSessionRepository userSessionRepository,
    IUserRepository userRepository,
    ITokenService tokenService,
    IUnitOfWork unitOfWork) : IRequestHandler<RefreshTokenCommand, Result<RefreshTokenResponse>>
{
    public async Task<Result<RefreshTokenResponse>> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        var existingToken = await refreshTokenRepository.GetByTokenAsync(request.Token, cancellationToken);
        if (existingToken is null || !existingToken.IsActive)
            return Error.Unauthorized("Auth.InvalidToken", "Refresh token is invalid or has expired.");

        var session = await userSessionRepository.GetByRefreshTokenAsync(request.Token, cancellationToken);
        if (session is null || session.IsRevoked)
            return Error.Unauthorized("Auth.SessionRevoked", "Session has been revoked.");

        var user = await userRepository.GetByIdAsync(existingToken.UserId, cancellationToken);
        if (user is null)
            return Error.NotFound("User.NotFound", "Associated user no longer exists.");

        var newRefreshTokenValue = tokenService.GenerateRefreshTokenValue();

        // Rotation: revoke old RT, issue new RT
        var newRefreshToken = Domain.Entities.RefreshToken.Create(
            user.Id,
            newRefreshTokenValue,
            tokenService.RefreshTokenExpirationDays,
            request.IpAddress);

        existingToken.Revoke(request.IpAddress, newRefreshTokenValue);

        // Update the session with the new RT and latest IP — session ID stays the same
        session.Refresh(newRefreshTokenValue, request.IpAddress);

        await refreshTokenRepository.AddAsync(newRefreshToken, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        var accessToken = tokenService.GenerateAccessToken(user, session.Id);
        var accessTokenExpiresAt = DateTime.UtcNow.AddMinutes(15);

        return new RefreshTokenResponse(accessToken, newRefreshTokenValue, accessTokenExpiresAt);
    }
}
