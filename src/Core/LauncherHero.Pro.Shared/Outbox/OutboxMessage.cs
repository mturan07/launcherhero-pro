namespace LauncherHero.Pro.Shared.Outbox;

public sealed class OutboxMessage
{
    public Guid Id { get; init; }
    public string Type { get; init; } = string.Empty;
    public string Content { get; init; } = string.Empty;
    public DateTime OccurredOnUtc { get; init; }
    public DateTime? ProcessedOnUtc { get; private set; }
    public string? Error { get; private set; }

    public void MarkAsProcessed() => ProcessedOnUtc = DateTime.UtcNow;

    // Permanent failure (type resolution, deserialization) — no retry.
    public void MarkAsFailed(string error)
    {
        Error = error;
        ProcessedOnUtc = DateTime.UtcNow;
    }

    // Transient failure (SMTP, network) — records the error but leaves ProcessedOnUtc null
    // so the next polling cycle will retry the message automatically.
    public void RecordError(string error) => Error = error;
}
