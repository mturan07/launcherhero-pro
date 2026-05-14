using System.ComponentModel.DataAnnotations;

namespace LauncherHero.Pro.Shared.Infrastructure.Redis;

public sealed class RedisOptions
{
    public const string SectionName = "Redis";

    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int ConnectRetry { get; init; } = 3;
}
