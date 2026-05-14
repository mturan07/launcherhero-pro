using LauncherHero.Pro.Identity.Domain.Events;
using LauncherHero.Pro.Identity.Domain.ValueObjects;
using LauncherHero.Pro.Shared.Common;
using LauncherHero.Pro.Shared.Domain;

namespace LauncherHero.Pro.Identity.Domain.Entities;

public sealed class User : BaseEntity
{
    private User() { }

    private readonly List<UserSession> _sessions = [];
    public IReadOnlyCollection<UserSession> Sessions => _sessions.AsReadOnly();

    public Email Email { get; private set; } = null!;
    public string PasswordHash { get; private set; } = null!;
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public bool IsEmailVerified { get; private set; }
    public UserRole Role { get; private set; }
    public bool IsMfaEnabled { get; private set; }
    public string? MfaSecret { get; private set; }

    public static Result<User> Create(string email, string passwordHash, string firstName, string lastName)
    {
        var emailResult = Email.Create(email);
        if (emailResult.IsFailure)
            return emailResult.Error;

        var user = new User
        {
            Id = Guid.NewGuid(),
            Email = emailResult.Value,
            PasswordHash = passwordHash,
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            IsEmailVerified = false,
            Role = UserRole.User
        };

        user.RaiseDomainEvent(UserCreatedDomainEvent.Create(user.Id, email, firstName.Trim()));
        return user;
    }

    public void VerifyEmail()
    {
        IsEmailVerified = true;
        SetUpdatedAt();
    }

    public void EnableMfa(string secret)
    {
        MfaSecret   = secret;
        IsMfaEnabled = true;
        SetUpdatedAt();
    }

    public void DisableMfa()
    {
        MfaSecret   = null;
        IsMfaEnabled = false;
        SetUpdatedAt();
    }
}

public enum UserRole
{
    User,
    Admin
}
