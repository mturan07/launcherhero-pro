using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using LauncherHero.Pro.Identity.Infrastructure.Email.Templates;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace LauncherHero.Pro.Identity.Infrastructure.Email;

internal sealed class EmailService(IOptions<SmtpOptions> options) : IEmailService
{
    private readonly SmtpOptions _opts = options.Value;

    public Task SendWelcomeEmailAsync(string to, string firstName, CancellationToken ct = default) =>
        SendAsync(to, "Welcome to LauncherHero!", EmailTemplates.Welcome(firstName), ct);

    public async Task SendAsync(string to, string subject, string body, CancellationToken ct = default)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_opts.FromDisplayName, _opts.User));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = subject;
        message.Body = new TextPart("html") { Text = body };

        using var client = new SmtpClient();

        var socketOptions = _opts.EnableSsl
            ? SecureSocketOptions.StartTls
            : SecureSocketOptions.None;

        await client.ConnectAsync(_opts.Host, _opts.Port, socketOptions, ct);
        await client.AuthenticateAsync(_opts.User, _opts.Pass, ct);
        await client.SendAsync(message, ct);
        await client.DisconnectAsync(quit: true, ct);
    }
}
