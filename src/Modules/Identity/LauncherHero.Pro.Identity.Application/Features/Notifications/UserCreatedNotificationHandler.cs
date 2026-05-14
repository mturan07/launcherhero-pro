using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using LauncherHero.Pro.Identity.Domain.Events;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LauncherHero.Pro.Identity.Application.Features.Notifications;

internal sealed class UserCreatedNotificationHandler(
    IEmailService emailService,
    ILogger<UserCreatedNotificationHandler> logger)
    : INotificationHandler<UserCreatedDomainEvent>
{
    public async Task Handle(UserCreatedDomainEvent notification, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Sending welcome email to {Email} for user {UserId}.",
            notification.Email, notification.UserId);

        await emailService.SendWelcomeEmailAsync(notification.Email, notification.FirstName, cancellationToken);

        logger.LogInformation("Welcome email sent to {Email}.", notification.Email);
    }
}
