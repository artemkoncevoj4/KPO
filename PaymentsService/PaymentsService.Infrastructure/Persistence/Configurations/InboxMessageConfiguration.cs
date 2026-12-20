using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentsService.Domain.Entities;

namespace PaymentsService.Infrastructure.Persistence.Configurations;

public class InboxMessageConfiguration : IEntityTypeConfiguration<InboxMessage>
{
    public void Configure(EntityTypeBuilder<InboxMessage> builder)
    {
        builder.ToTable("inbox_messages");
        builder.HasKey(i => i.MessageId);                   // ← PK = дедупликация
        builder.Property(i => i.Type).HasMaxLength(200).IsRequired();
        builder.Property(i => i.ReceivedAt).IsRequired();
    }
}