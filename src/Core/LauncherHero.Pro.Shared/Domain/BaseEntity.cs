namespace LauncherHero.Pro.Shared.Domain;

public abstract class BaseEntity
{
    protected BaseEntity() { }
    protected BaseEntity(Guid id) => Id = id;

    public Guid Id { get; protected set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; private set; } = DateTime.UtcNow;

    private readonly List<IDomainEvent> _domainEvents = [];
    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void RaiseDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);
    public void ClearDomainEvents() => _domainEvents.Clear();

    public void SetUpdatedAt() => UpdatedAt = DateTime.UtcNow;
}
