using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using LauncherHero.Pro.Identity.Application.Features.Login;
using LauncherHero.Pro.Identity.Domain.Entities;
using LauncherHero.Pro.Identity.Domain.Repositories;
using LauncherHero.Pro.Shared.Common;
using MediatR;
using DomainRefreshToken = LauncherHero.Pro.Identity.Domain.Entities.RefreshToken;

namespace LauncherHero.Pro.Identity.Application.Features.Mfa;

internal sealed class VerifyMfaCommandHandler(
    IUserRepository userRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IUserSessionRepository userSessionRepository,
    ITotpService totpService,
    ITokenService tokenService,
    ISecurityAuditService securityAudit,
    IUnitOfWork unitOfWork)
    : IRequestHandler<VerifyMfaCommand, Result<LoginUserResponse>>
{
    public async Task<Result<LoginUserResponse>> Handle(
        VerifyMfaCommand request,
        CancellationToken cancellationToken)
    {
        var userId = tokenService.ValidateMfaToken(request.MfaToken);
        if (userId is null)
            return Error.Unauthorized("Mfa.InvalidToken", "MFA token is invalid or has expired.");

        var user = await userRepository.GetByIdAsync(userId.Value, cancellationToken);
        if (user is null)
            return Error.NotFound("User.NotFound", "User not found.");

        if (!user.IsMfaEnabled || string.IsNullOrEmpty(user.MfaSecret))
            return Error.Unauthorized("Mfa.NotEnabled", "MFA is not enabled for this account.");

        if (!totpService.ValidateCode(user.MfaSecret, request.Code))
        {
            await securityAudit.LogAsync(new SecurityAuditEvent(
                SecurityEventTypes.MfaFailure, user.Email.Value, false,
                request.IpAddress, request.UserAgent, user.Id,
                Details: "Invalid TOTP code"), cancellationToken);

            return Error.Unauthorized("Mfa.InvalidCode", "The TOTP code is invalid.");
        }

        var refreshTokenValue = tokenService.GenerateRefreshTokenValue();

        var session = UserSession.Create(
            user.Id,
            refreshTokenValue,
            request.DeviceId ?? Guid.NewGuid().ToString(),
            request.DeviceName,
            request.IpAddress,
            request.UserAgent);

        var refreshToken = DomainRefreshToken.Create(
            user.Id,
            refreshTokenValue,
            tokenService.RefreshTokenExpirationDays,
            request.IpAddress);

        var accessToken        = tokenService.GenerateAccessToken(user, session.Id);
        var accessTokenExpires = DateTime.UtcNow.AddMinutes(15);

        await userSessionRepository.AddAsync(session, cancellationToken);
        await refreshTokenRepository.AddAsync(refreshToken, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        await securityAudit.LogAsync(new SecurityAuditEvent(
            SecurityEventTypes.MfaSuccess, user.Email.Value, true,
            request.IpAddress, request.UserAgent, user.Id), cancellationToken);

        return LoginUserResponse.Authenticated(accessToken, refreshTokenValue, accessTokenExpires);
    }
}
