using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using LauncherHero.Pro.Identity.Domain.Entities;
using LauncherHero.Pro.Identity.Domain.Repositories;
using LauncherHero.Pro.Shared.Common;
using MediatR;
using DomainRefreshToken = LauncherHero.Pro.Identity.Domain.Entities.RefreshToken;

namespace LauncherHero.Pro.Identity.Application.Features.Login;

internal sealed class LoginUserQueryHandler(
    IUserRepository userRepository,
    IRefreshTokenRepository refreshTokenRepository,
    IUserSessionRepository userSessionRepository,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    ISecurityAuditService securityAudit,
    IUnitOfWork unitOfWork) : IRequestHandler<LoginUserQuery, Result<LoginUserResponse>>
{
    public async Task<Result<LoginUserResponse>> Handle(
        LoginUserQuery request,
        CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByEmailAsync(request.Email, cancellationToken);
        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            await securityAudit.LogAsync(new SecurityAuditEvent(
                SecurityEventTypes.LoginFailure, request.Email, false,
                request.IpAddress, request.UserAgent), cancellationToken);

            return Error.Unauthorized("Auth.InvalidCredentials", "Invalid email or password.");
        }

        // MFA gate — issue a short-lived token and require a second factor
        if (user.IsMfaEnabled)
        {
            var mfaToken = tokenService.GenerateMfaToken(user.Id);

            await securityAudit.LogAsync(new SecurityAuditEvent(
                SecurityEventTypes.MfaRequired, request.Email, true,
                request.IpAddress, request.UserAgent, user.Id), cancellationToken);

            return LoginUserResponse.PendingMfa(mfaToken);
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
        var accessTokenExpiresAt = DateTime.UtcNow.AddMinutes(15);

        await userSessionRepository.AddAsync(session, cancellationToken);
        await refreshTokenRepository.AddAsync(refreshToken, cancellationToken);
        await unitOfWork.CommitAsync(cancellationToken);

        await securityAudit.LogAsync(new SecurityAuditEvent(
            SecurityEventTypes.LoginSuccess, request.Email, true,
            request.IpAddress, request.UserAgent, user.Id), cancellationToken);

        return LoginUserResponse.Authenticated(accessToken, refreshTokenValue, accessTokenExpiresAt);
    }
}
