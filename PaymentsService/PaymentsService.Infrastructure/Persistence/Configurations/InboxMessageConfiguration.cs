using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentsService.Domain.Entities;

namespace PaymentsService.Infrastructure.Persistence.Configurations;

public class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
{
    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable("inbox_messages");
        builder.HasKey(i => i.MessageId).HasName("pk_inbox_messages");

        builder.Property(i => i.MessageId).HasColumnName("message_id");
        builder.Property(i => i.Type).HasColumnName("type").HasMaxLength(200).IsRequired();
        builder.Property(i => i.ReceivedAt).HasColumnName("received_at").IsRequired();
    }
}