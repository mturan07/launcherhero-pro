using System.ComponentModel.DataAnnotations;

namespace LauncherHero.Pro.Shared.Infrastructure.RateLimiting;

public sealed class RateLimitPolicyOptions
{
    [Range(1, int.MaxValue)]
    public int PermitLimit { get; init; } = 10;

    [Range(1, int.MaxValue)]
    public int WindowSeconds { get; init; } = 60;
}
