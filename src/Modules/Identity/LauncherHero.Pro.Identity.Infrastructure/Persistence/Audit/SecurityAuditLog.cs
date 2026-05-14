namespace LauncherHero.Pro.Identity.Infrastructure.Persistence.Audit;

// Infrastructure-only — security event record, never part of the domain model.
internal sealed class SecurityAuditLog
{
    public Guid     Id          { get; init; } = Guid.NewGuid();
    public string   EventType   { get; init; } = string.Empty;
    public string   Email       { get; init; } = string.Empty;
    public bool     IsSuccess   { get; init; }
    public Guid?    UserId      { get; init; }
    public string   IpAddress   { get; init; } = string.Empty;
    public string?  UserAgent   { get; init; }
    public string?  Details     { get; init; }
    public DateTime OccurredAt  { get; init; } = DateTime.UtcNow;
}
