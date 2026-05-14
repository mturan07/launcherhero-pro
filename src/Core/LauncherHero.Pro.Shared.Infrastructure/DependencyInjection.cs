using LauncherHero.Pro.Shared.Caching;
using LauncherHero.Pro.Shared.Correlation;
using LauncherHero.Pro.Shared.Infrastructure.Caching;
using LauncherHero.Pro.Shared.Infrastructure.HealthChecks;
using LauncherHero.Pro.Shared.Infrastructure.Idempotency;
using LauncherHero.Pro.Shared.Infrastructure.Redis;
using LauncherHero.Pro.Shared.Infrastructure.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace LauncherHero.Pro.Shared.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddSharedInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<RedisOptions>()
            .Bind(configuration.GetSection(RedisOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        var redisOptions = configuration
            .GetSection(RedisOptions.SectionName)
            .Get<RedisOptions>()!;

        var configOptions = ConfigurationOptions.Parse(redisOptions.ConnectionString);
        configOptions.ConnectRetry = redisOptions.ConnectRetry;

        services.AddSingleton<IConnectionMultiplexer>(
            _ => ConnectionMultiplexer.Connect(configOptions));

        services.AddStackExchangeRedisCache(opts =>
            opts.Configuration = redisOptions.ConnectionString);

        services.AddScoped<ICacheService, RedisCacheService>();
        services.AddScoped<ICorrelationIdProvider, HttpContextCorrelationIdProvider>();
        services.AddScoped<IIdempotencyStore, RedisIdempotencyStore>();

        services.AddHealthChecks()
            .AddCheck<RedisHealthCheck>("redis");

        return services;
    }
}
