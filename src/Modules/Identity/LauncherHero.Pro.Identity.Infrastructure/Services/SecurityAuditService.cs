using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using LauncherHero.Pro.Identity.Infrastructure.Persistence;
using LauncherHero.Pro.Identity.Infrastructure.Persistence.Audit;
using Microsoft.Extensions.Logging;

namespace LauncherHero.Pro.Identity.Infrastructure.Services;

internal sealed class SecurityAuditService(
    IdentityDbContext dbContext,
    ILogger<SecurityAuditService> logger)
    : ISecurityAuditService
{
    public async Task LogAsync(SecurityAuditEvent evt, CancellationToken ct = default)
    {
        try
        {
            var entry = new SecurityAuditLog
            {
                EventType  = evt.EventType,
                Email      = evt.Email,
                IsSuccess  = evt.IsSuccess,
                UserId     = evt.UserId,
                IpAddress  = evt.IpAddress,
                UserAgent  = evt.UserAgent,
                Details    = evt.Details,
                OccurredAt = DateTime.UtcNow
            };

            dbContext.SecurityAuditLogs.Add(entry);
            await dbContext.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            // Audit failure must never break the auth flow — fall back to structured log.
            logger.LogError(ex,
                "Security audit write failed. Event={EventType} Email={Email} Success={IsSuccess} IP={IpAddress}",
                evt.EventType, evt.Email, evt.IsSuccess, evt.IpAddress);
        }
    }
}
