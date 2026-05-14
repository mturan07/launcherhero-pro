namespace LauncherHero.Pro.Identity.Infrastructure.Persistence.Audit;

// Infrastructure-only — never crosses into Domain or Application layers
internal sealed class AuditLog
{
    public Guid     Id              { get; init; }
    public string?  UserId          { get; init; }
    public string   TableName       { get; init; } = string.Empty;
    public string   Action          { get; init; } = string.Empty;
    public DateTime Timestamp       { get; init; }
    public string   PrimaryKey      { get; init; } = string.Empty;
    public string?  OldValues       { get; init; }
    public string?  NewValues       { get; init; }
    public string?  AffectedColumns { get; init; }
}
