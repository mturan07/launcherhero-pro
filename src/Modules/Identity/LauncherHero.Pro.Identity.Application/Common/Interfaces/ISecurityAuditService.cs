namespace LauncherHero.Pro.Identity.Application.Common.Interfaces;

public interface ISecurityAuditService
{
    Task LogAsync(SecurityAuditEvent evt, CancellationToken ct = default);
}

public sealed record SecurityAuditEvent(
    string  EventType,
    string  Email,
    bool    IsSuccess,
    string  IpAddress,
    string? UserAgent  = null,
    Guid?   UserId     = null,
    string? Details    = null);

public static class SecurityEventTypes
{
    public const string LoginSuccess  = "login.success";
    public const string LoginFailure  = "login.failure";
    public const string MfaRequired   = "login.mfa_required";
    public const string MfaSuccess    = "mfa.success";
    public const string MfaFailure    = "mfa.failure";
}
