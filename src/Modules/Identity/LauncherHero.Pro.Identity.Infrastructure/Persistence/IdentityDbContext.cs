using LauncherHero.Pro.Identity.Application.Common.Interfaces;
using LauncherHero.Pro.Identity.Domain.Entities;
using LauncherHero.Pro.Identity.Infrastructure.Persistence.Audit;
using LauncherHero.Pro.Shared.Outbox;
using Microsoft.EntityFrameworkCore;

namespace LauncherHero.Pro.Identity.Infrastructure.Persistence;

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options)
    : DbContext(options), IUnitOfWork
{
    public DbSet<User>              Users              => Set<User>();
    public DbSet<RefreshToken>      RefreshTokens      => Set<RefreshToken>();
    public DbSet<UserSession>       UserSessions       => Set<UserSession>();
    public DbSet<OutboxMessage>     OutboxMessages     => Set<OutboxMessage>();
    internal DbSet<AuditLog>        AuditLogs          => Set<AuditLog>();
    internal DbSet<SecurityAuditLog> SecurityAuditLogs => Set<SecurityAuditLog>();

    public Task<int> CommitAsync(CancellationToken ct = default) => SaveChangesAsync(ct);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("identity");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
