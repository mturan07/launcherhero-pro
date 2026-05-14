using System.Diagnostics;
using System.Reflection;
using System.Text.Json;
using LauncherHero.Pro.Shared.Correlation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LauncherHero.Pro.Shared.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger,
    ICorrelationIdProvider correlationIdProvider)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const int SlowRequestThresholdMs = 500;

    private static readonly string[] SensitiveTerms =
        ["password", "token", "creditcard", "secret", "hash", "salt", "key", "cvv", "ssn"];

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = false };

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName  = typeof(TRequest).Name;
        var correlationId = correlationIdProvider.Get();
        var sw            = Stopwatch.StartNew();

        try
        {
            if (logger.IsEnabled(LogLevel.Debug))
                logger.LogDebug(
                    "Handling {RequestName} [{CorrelationId}] Payload: {Payload}",
                    requestName, correlationId, Sanitize(request));
            else
                logger.LogInformation(
                    "Handling {RequestName} [{CorrelationId}]",
                    requestName, correlationId);

            var response = await next();

            sw.Stop();

            if (sw.ElapsedMilliseconds > SlowRequestThresholdMs)
                logger.LogWarning(
                    "Long Running Request: {RequestName} [{CorrelationId}] took {ExecutionTime}ms",
                    requestName, correlationId, sw.ElapsedMilliseconds);

            if (logger.IsEnabled(LogLevel.Debug))
                logger.LogDebug(
                    "Handled {RequestName} [{CorrelationId}] in {ExecutionTime}ms ResponsePayload: {ResponsePayload}",
                    requestName, correlationId, sw.ElapsedMilliseconds, Sanitize(response));
            else
                logger.LogInformation(
                    "Handled {RequestName} [{CorrelationId}] in {ExecutionTime}ms",
                    requestName, correlationId, sw.ElapsedMilliseconds);

            return response;
        }
        catch (Exception ex)
        {
            sw.Stop();
            logger.LogError(ex,
                "Request {RequestName} [{CorrelationId}] failed after {ExecutionTime}ms. Payload: {Payload}",
                requestName, correlationId, sw.ElapsedMilliseconds, Sanitize(request));
            throw;
        }
    }

    private static string Sanitize<T>(T? obj)
    {
        if (obj is null) return "null";

        try
        {
            var props = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);
            var dict  = new Dictionary<string, object?>(props.Length);

            foreach (var prop in props)
            {
                dict[prop.Name] = IsSensitive(prop.Name)
                    ? "***MASKED***"
                    : prop.GetValue(obj);
            }

            return JsonSerializer.Serialize(dict, JsonOptions);
        }
        catch
        {
            return typeof(T).Name;
        }
    }

    private static bool IsSensitive(string name) =>
        SensitiveTerms.Any(t => name.Contains(t, StringComparison.OrdinalIgnoreCase));
}
