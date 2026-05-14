using LauncherHero.Pro.Shared.Common;

namespace LauncherHero.Pro.Identity.Domain.ValueObjects;

public sealed class Email
{
    public string Value { get; }

    private Email(string value) => Value = value;

    public static Result<Email> Create(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return Error.Validation("Email.Empty", "Email cannot be empty.");

        if (!email.Contains('@') || email.Length > 254)
            return Error.Validation("Email.Invalid", "Email format is invalid.");

        return new Email(email.ToLowerInvariant().Trim());
    }

    public override string ToString() => Value;
    public override bool Equals(object? obj) => obj is Email other && Value == other.Value;
    public override int GetHashCode() => Value.GetHashCode();
}
