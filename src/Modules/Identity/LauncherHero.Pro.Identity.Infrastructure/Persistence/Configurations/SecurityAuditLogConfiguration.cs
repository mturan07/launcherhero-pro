using LauncherHero.Pro.Identity.Infrastructure.Persistence.Audit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LauncherHero.Pro.Identity.Infrastructure.Persistence.Configurations;

internal sealed class SecurityAuditLogConfiguration : IEntityTypeConfiguration<SecurityAuditLog>
{
    public void Configure(EntityTypeBuilder<SecurityAuditLog> builder)
    {
        builder.ToTable("security_audit_logs");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id)
            .HasColumnType("uuid")
            .ValueGeneratedNever();

        builder.Property(s => s.EventType)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(s => s.Email)
            .HasMaxLength(254)
            .IsRequired();

        builder.Property(s => s.IsSuccess)
            .IsRequired();

        builder.Property(s => s.UserId)
            .HasColumnType("uuid");

        builder.Property(s => s.IpAddress)
            .HasMaxLength(45)
            .IsRequired();

        builder.Property(s => s.UserAgent)
            .HasMaxLength(512);

        builder.Property(s => s.Details)
            .HasMaxLength(1000);

        builder.Property(s => s.OccurredAt)
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasIndex(s => s.OccurredAt)
            .HasDatabaseName("ix_security_audit_logs_occurred_at");

        builder.HasIndex(s => new { s.Email, s.EventType })
            .HasDatabaseName("ix_security_audit_logs_email_event");
    }
}
