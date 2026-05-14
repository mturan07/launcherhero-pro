namespace LauncherHero.Pro.Identity.Application.Common.Interfaces;

public interface IEmailService
{
    Task SendAsync(string to, string subject, string body, CancellationToken ct = default);

    // Pre-canned template methods — implementations render the full HTML in Infrastructure.
    Task SendWelcomeEmailAsync(string to, string firstName, CancellationToken ct = default);
}
