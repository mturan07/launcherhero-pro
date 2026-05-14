using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using LauncherHero.Pro.Identity.Domain.Repositories;
using LauncherHero.Pro.Identity.Infrastructure.Services;
using LauncherHero.Pro.Identity.Infrastructure.BackgroundJobs;
using LauncherHero.Pro.Identity.Infrastructure.Email;
using LauncherHero.Pro.Identity.Infrastructure.Middleware;
using LauncherHero.Pro.Identity.Infrastructure.Persistence;
using LauncherHero.Pro.Identity.Infrastructure.Persistence.Interceptors;
using LauncherHero.Pro.Identity.Infrastructure.Repositories;
using LauncherHero.Pro.Identity.Infrastructure.Services;
using LauncherHero.Pro.Shared.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LauncherHero.Pro.Identity.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddIdentityInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<ConvertDomainEventsToOutboxMessagesInterceptor>();
        services.AddScoped<AuditInterceptor>();

        services.AddDbContext<IdentityDbContext>((sp, opts) =>
            opts.UseNpgsql(
                    configuration.GetConnectionString("Identity"),
                    npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history", "identity"))
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(
                    sp.GetRequiredService<ConvertDomainEventsToOutboxMessagesInterceptor>(),
                    sp.GetRequiredService<AuditInterceptor>()));

        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<IdentityDbContext>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IUserSessionRepository, UserSessionRepository>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();

        services.AddOptions<JwtOptions>()
            .Bind(configuration.GetSection(JwtOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<ITokenService, TokenService>();
        services.AddScoped<ITotpService, TotpService>();
        services.AddScoped<ICurrentUser, CurrentUserService>();
        services.AddScoped<ISecurityAuditService, SecurityAuditService>();

        services.AddHealthChecks()
            .AddDbContextCheck<IdentityDbContext>("postgres");

        services.AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddScoped<IEmailService, EmailService>();

        services.AddHostedService<OutboxProcessor>();

        return services;
    }
}
