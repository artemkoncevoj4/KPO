using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrdersService.Infrastructure.Persistence.Entities;

namespace OrdersService.Infrastructure.Persistence.Configurations;

public sealed class OutboxMessageConfiguration
    : IEntityTypeConfiguration<OutboxMessageEntity>
{
    public void Configure(EntityTypeBuilder<OutboxMessageEntity> b)
    {
        b.ToTable("outbox");
        b.HasKey(x => x.MessageId);

        b.Property(x => x.MessageId)
            .HasColumnName("message_id")
            .HasMaxLength(64)
            .IsRequired();

        b.Property(x => x.Type)
            .HasColumnName("type")
            .HasMaxLength(64)
            .IsRequired();

        b.Property(x => x.Payload)
            .HasColumnName("payload")
            .IsRequired();

        b.Property(x => x.ArrivedAt)
            .HasColumnName("occurred_at")
            .IsRequired();

        b.Property(x => x.PublishedAt)
            .HasColumnName("published_at");

        b.Property(x => x.RetryCount)
            .HasColumnName("retry_count")
            .HasDefaultValue(0)
            .IsRequired();

        b.Property(x => x.LastError)
            .HasColumnName("last_error")
            .HasMaxLength(2048);

        // Индексируются только ожидающие строки.
        b.HasIndex(x => x.ArrivedAt)
            .HasDatabaseName("ix_outbox_pending")
            .HasFilter("published_at IS NULL");
    }
}