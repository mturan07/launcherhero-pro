using System.ComponentModel.DataAnnotations;

namespace LauncherHero.Pro.Identity.Infrastructure.Email;

internal sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    [Required] public string Host            { get; init; } = string.Empty;
    [Range(1, 65535)] public int Port        { get; init; } = 587;
    [Required] public string User            { get; init; } = string.Empty;
    [Required] public string Pass            { get; init; } = string.Empty;
    public bool   EnableSsl                  { get; init; } = true;
    public string FromDisplayName            { get; init; } = "LauncherHero";
}
