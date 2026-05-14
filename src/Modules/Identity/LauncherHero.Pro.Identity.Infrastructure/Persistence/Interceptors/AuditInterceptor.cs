using System.Text.Json;
using LauncherHero.Pro.Identity.Infrastructure.Persistence.Audit;
using LauncherHero.Pro.Shared.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace LauncherHero.Pro.Identity.Infrastructure.Persistence.Interceptors;

internal sealed class AuditInterceptor(ICurrentUser currentUser) : SaveChangesInterceptor
{
    // Columns whose names contain any of these terms are excluded from audit output.
    private static readonly string[] IgnoreList =
    [
        "password", "hash", "salt", "token", "secret", "key"
    ];

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is not null)
            CaptureAuditEntries(eventData.Context);

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    // ── Entry capture ────────────────────────────────────────────────────────

    private void CaptureAuditEntries(DbContext context)
    {
        var entries = context.ChangeTracker
            .Entries()
            .Where(e => e.Entity is not AuditLog          // ← no infinite loop
                     && !e.Metadata.IsOwned()              // ← skip owned value objects
                     && e.State is EntityState.Added
                               or EntityState.Modified
                               or EntityState.Deleted)
            .ToList();

        if (entries.Count == 0) return;

        var userId    = currentUser.UserId?.ToString();
        var timestamp = DateTime.UtcNow;

        context.Set<AuditLog>().AddRange(
            entries.Select(e => Build(e, userId, timestamp)));
    }

    // ── AuditLog builder ─────────────────────────────────────────────────────

    private static AuditLog Build(EntityEntry entry, string? userId, DateTime timestamp)
    {
        var tableName = entry.Metadata.GetTableName() ?? entry.Metadata.Name;

        var action = entry.State switch
        {
            EntityState.Added    => "Insert",
            EntityState.Modified => "Update",
            EntityState.Deleted  => "Delete",
            _                    => "Unknown"
        };

        string? oldValuesJson       = null;
        string? newValuesJson       = null;
        string? affectedColumnsJson = null;

        switch (entry.State)
        {
            case EntityState.Added:
                newValuesJson = ToJson(
                    entry.Properties
                         .Where(p => !IsSensitive(p.Metadata.Name))
                         .ToDictionary(p => p.Metadata.Name, p => p.CurrentValue));
                break;

            case EntityState.Deleted:
                oldValuesJson = ToJson(
                    entry.Properties
                         .Where(p => !IsSensitive(p.Metadata.Name))
                         .ToDictionary(p => p.Metadata.Name, p => p.OriginalValue));
                break;

            case EntityState.Modified:
                var modified = entry.Properties
                    .Where(p => p.IsModified && !IsSensitive(p.Metadata.Name))
                    .ToList();

                if (modified.Count > 0)
                {
                    oldValuesJson       = ToJson(modified.ToDictionary(p => p.Metadata.Name, p => p.OriginalValue));
                    newValuesJson       = ToJson(modified.ToDictionary(p => p.Metadata.Name, p => p.CurrentValue));
                    affectedColumnsJson = ToJson(modified.Select(p => p.Metadata.Name).ToList());
                }
                break;
        }

        return new AuditLog
        {
            Id              = Guid.NewGuid(),
            UserId          = userId,
            TableName       = tableName,
            Action          = action,
            Timestamp       = timestamp,
            PrimaryKey      = GetPrimaryKey(entry),
            OldValues       = oldValuesJson,
            NewValues       = newValuesJson,
            AffectedColumns = affectedColumnsJson
        };
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static string GetPrimaryKey(EntityEntry entry)
    {
        var keyProps = entry.Metadata.FindPrimaryKey()?.Properties;
        if (keyProps is null || keyProps.Count == 0) return string.Empty;

        return string.Join(",", keyProps.Select(p =>
        {
            var prop  = entry.Property(p.Name);
            var value = entry.State == EntityState.Deleted ? prop.OriginalValue : prop.CurrentValue;
            return value?.ToString() ?? string.Empty;
        }));
    }

    private static bool IsSensitive(string propertyName) =>
        IgnoreList.Any(term => propertyName.Contains(term, StringComparison.OrdinalIgnoreCase));

    private static string ToJson<T>(T value) =>
        JsonSerializer.Serialize(value, JsonOptions);
}
