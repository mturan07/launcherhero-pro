using System.Text.Json;
using LauncherHero.Pro.Identity.Infrastructure.Persistence;
using LauncherHero.Pro.Shared.Domain;
using LauncherHero.Pro.Shared.Outbox;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace LauncherHero.Pro.Identity.Infrastructure.BackgroundJobs;

internal sealed class OutboxProcessor(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxProcessor> logger) : BackgroundService
{
    private static readonly TimeSpan PollingInterval = TimeSpan.FromSeconds(10);
    private const int BatchSize = 20;

    private static readonly JsonSerializerOptions DeserializerOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingMessagesAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Unhandled error in OutboxProcessor loop.");
            }

            await Task.Delay(PollingInterval, stoppingToken);
        }
    }

    private async Task ProcessPendingMessagesAsync(CancellationToken ct)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();

        var messages = await dbContext.OutboxMessages
            .Where(m => m.ProcessedOnUtc == null)
            .OrderBy(m => m.OccurredOnUtc)
            .Take(BatchSize)
            .ToListAsync(ct);

        if (messages.Count == 0)
            return;

        foreach (var message in messages)
            await ProcessMessageAsync(message, publisher, ct);

        await dbContext.SaveChangesAsync(ct);

        logger.LogInformation(
            "OutboxProcessor: processed {Count} message(s).",
            messages.Count(m => m.Error is null));
    }

    private async Task ProcessMessageAsync(OutboxMessage message, IPublisher publisher, CancellationToken ct)
    {
        try
        {
            var type = Type.GetType(message.Type);
            if (type is null)
            {
                message.MarkAsFailed($"Type '{message.Type}' could not be resolved.");
                logger.LogWarning("OutboxProcessor: unknown type for message {Id}: {Type}", message.Id, message.Type);
                return;
            }

            var domainEvent = JsonSerializer.Deserialize(message.Content, type, DeserializerOptions) as IDomainEvent;
            if (domainEvent is null)
            {
                message.MarkAsFailed("Deserialization returned null.");
                logger.LogWarning("OutboxProcessor: failed to deserialize message {Id}.", message.Id);
                return;
            }

            await publisher.Publish(domainEvent, ct);
            message.MarkAsProcessed();
        }
        catch (Exception ex)
        {
            // Transient failure (SMTP unavailable, network timeout, etc.)
            // RecordError leaves ProcessedOnUtc null → next polling cycle will retry.
            message.RecordError(ex.Message);
            logger.LogError(ex, "OutboxProcessor: error publishing message {Id}.", message.Id);
        }
    }
}
