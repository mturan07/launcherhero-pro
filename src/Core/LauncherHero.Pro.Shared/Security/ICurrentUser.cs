namespace LauncherHero.Pro.Shared.Security;

public interface ICurrentUser
{
    Guid?   UserId      { get; }
    Guid?   SessionId   { get; }
    string? Email       { get; }
    string? Role        { get; }
    bool    IsAuthenticated { get; }
}
