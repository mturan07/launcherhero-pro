namespace LauncherHero.Pro.Shared.RateLimiting;

public static class RateLimitingPolicies
{
    public const string Login    = "rl_login";
    public const string Register = "rl_register";
    public const string Refresh  = "rl_refresh";
    public const string Global   = "rl_global";
    public const string User     = "rl_user";
}
