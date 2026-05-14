using LauncherHero.Pro.Shared.Domain;

namespace LauncherHero.Pro.Identity.Domain.Entities;

public sealed class UserSession : BaseEntity
{
    private UserSession() { }

    public Guid   UserId     { get; private set; }
    public string RefreshToken { get; private set; } = string.Empty;
    public string DeviceId   { get; private set; } = string.Empty;
    public string DeviceName { get; private set; } = string.Empty;
    public string IpAddress  { get; private set; } = string.Empty;
    public string UserAgent  { get; private set; } = string.Empty;
    public DateTime LastSeenAt { get; private set; }
    public bool   IsRevoked  { get; private set; }

    // EF navigation
    public User User { get; private set; } = null!;

    public static UserSession Create(
        Guid   userId,
        string refreshToken,
        string deviceId,
        string deviceName,
        string ipAddress,
        string userAgent)
    {
        return new UserSession
        {
            Id           = Guid.NewGuid(),
            UserId       = userId,
            RefreshToken = refreshToken,
            DeviceId     = deviceId,
            DeviceName   = deviceName,
            IpAddress    = ipAddress,
            UserAgent    = userAgent,
            LastSeenAt   = DateTime.UtcNow,
            IsRevoked    = false
        };
    }

    public void Refresh(string newRefreshToken, string ipAddress)
    {
        RefreshToken = newRefreshToken;
        IpAddress    = ipAddress;
        LastSeenAt   = DateTime.UtcNow;
        SetUpdatedAt();
    }

    public void Revoke()
    {
        IsRevoked = true;
        SetUpdatedAt();
    }
}
