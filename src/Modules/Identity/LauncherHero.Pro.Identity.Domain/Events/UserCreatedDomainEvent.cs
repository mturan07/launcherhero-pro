using LauncherHero.Pro.Shared.Domain;

namespace LauncherHero.Pro.Identity.Domain.Events;

public sealed record UserCreatedDomainEvent(
    Guid EventId,
    DateTime OccurredOn,
    Guid UserId,
    string Email,
    string FirstName) : IDomainEvent
{
    public static UserCreatedDomainEvent Create(Guid userId, string email, string firstName) =>
        new(Guid.NewGuid(), DateTime.UtcNow, userId, email, firstName);
}
