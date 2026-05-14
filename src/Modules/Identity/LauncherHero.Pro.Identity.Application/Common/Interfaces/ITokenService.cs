using LauncherHero.Pro.Identity.Domain.Entities;

namespace LauncherHero.Pro.Identity.Application.Common.Interfaces;

public interface ITokenService
{
    string GenerateAccessToken(User user, Guid sessionId);
    string GenerateRefreshTokenValue();
    int RefreshTokenExpirationDays { get; }

    // Short-lived (5 min) MFA-pending token; carries only UserId and type="mfa".
    string  GenerateMfaToken(Guid userId);
    Guid?   ValidateMfaToken(string token);   // returns userId, or null if invalid/expired
}
