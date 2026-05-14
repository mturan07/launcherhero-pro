using LauncherHero.Pro.Shared.Outbox;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LauncherHero.Pro.Identity.Infrastructure.Persistence.Configurations;

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id)
            .HasColumnName("id")
            .HasColumnType("uuid")
            .ValueGeneratedNever();

        builder.Property(m => m.Type)
            .HasColumnName("type")
            .HasMaxLength(512)
            .IsRequired();

        builder.Property(m => m.Content)
            .HasColumnName("content")
            .HasColumnType("jsonb")
            .IsRequired();

        builder.Property(m => m.OccurredOnUtc)
            .HasColumnName("occurred_on_utc")
            .HasColumnType("timestamptz");

        builder.Property(m => m.ProcessedOnUtc)
            .HasColumnName("processed_on_utc")
            .HasColumnType("timestamptz");

        builder.Property(m => m.Error)
            .HasColumnName("error")
            .HasMaxLength(2000);

        builder.HasIndex(m => m.ProcessedOnUtc)
            .HasDatabaseName("ix_outbox_messages_processed_on_utc");
    }
}
