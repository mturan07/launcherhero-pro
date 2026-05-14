using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Hosting;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace LauncherHero.Pro.Shared.Infrastructure.Logging;

public static class LoggingExtensions
{
    // ── Host: Serilog provider configuration ─────────────────────────────────
    public static IHostBuilder AddProLogging(this IHostBuilder host) =>
        host.UseSerilog((ctx, config) =>
        {
            config
                .ReadFrom.Configuration(ctx.Configuration)
                .Enrich.FromLogContext()
                .Enrich.WithMachineName()
                .Enrich.WithEnvironmentName()
                .Enrich.WithThreadId()
                .WriteTo.Console(
                    outputTemplate:
                        "[{Timestamp:HH:mm:ss} {Level:u3}] [{CorrelationId}] {Message:lj}{NewLine}{Exception}")
                .WriteTo.File(
                    formatter: new CompactJsonFormatter(),
                    path: "logs/launcherhero-.log",
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 30,
                    fileSizeLimitBytes: 100_000_000);
        });

    // ── Middleware: HTTP request logging ─────────────────────────────────────
    public static IApplicationBuilder UseProRequestLogging(this IApplicationBuilder app) =>
        app.UseSerilogRequestLogging(opts =>
        {
            opts.MessageTemplate =
                "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.000}ms";

            opts.GetLevel = (ctx, _, ex) =>
                ex is not null || ctx.Response.StatusCode >= 500 ? LogEventLevel.Error   :
                ctx.Response.StatusCode >= 400                   ? LogEventLevel.Warning :
                LogEventLevel.Information;

            opts.EnrichDiagnosticContext = (diagCtx, httpCtx) =>
            {
                diagCtx.Set("RequestHost",   httpCtx.Request.Host.Value);
                diagCtx.Set("RequestScheme", httpCtx.Request.Scheme);
                diagCtx.Set("UserAgent",     httpCtx.Request.Headers.UserAgent.ToString());
            };
        });
}
