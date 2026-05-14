using LauncherHero.Pro.Identity.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LauncherHero.Pro.Identity.Infrastructure.Persistence.Configurations;

internal sealed class UserSessionConfiguration : IEntityTypeConfiguration<UserSession>
{
    public void Configure(EntityTypeBuilder<UserSession> builder)
    {
        builder.ToTable("user_sessions");

        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever();

        builder.Property(s => s.UserId)
            .HasColumnName("user_id")
            .HasColumnType("uuid")
            .IsRequired();

        builder.Property(s => s.RefreshToken)
            .HasColumnName("refresh_token")
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(s => s.DeviceId)
            .HasColumnName("device_id")
            .HasMaxLength(128)
            .IsRequired();

        builder.Property(s => s.DeviceName)
            .HasColumnName("device_name")
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(s => s.IpAddress)
            .HasColumnName("ip_address")
            .HasMaxLength(45)
            .IsRequired();

        builder.Property(s => s.UserAgent)
            .HasColumnName("user_agent")
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(s => s.LastSeenAt)
            .HasColumnName("last_seen_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(s => s.IsRevoked)
            .HasColumnName("is_revoked")
            .HasDefaultValue(false)
            .IsRequired();

        builder.Property(s => s.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(s => s.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasOne(s => s.User)
            .WithMany(u => u.Sessions)
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(s => s.UserId)
            .HasDatabaseName("ix_user_sessions_user_id");

        builder.HasIndex(s => s.RefreshToken)
            .IsUnique()
            .HasDatabaseName("ix_user_sessions_refresh_token");

        builder.HasIndex(s => new { s.UserId, s.IsRevoked })
            .HasDatabaseName("ix_user_sessions_user_id_is_revoked");

        builder.Ignore(s => s.DomainEvents);
    }
}
