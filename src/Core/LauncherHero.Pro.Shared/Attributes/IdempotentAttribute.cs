namespace LauncherHero.Pro.Shared.Attributes;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public sealed class IdempotentAttribute : Attribute
{
    public int CacheTimeInMinutes { get; init; } = 60;
}
