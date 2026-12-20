using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentsService.Domain.Entities;

namespace PaymentsService.Infrastructure.Persistence.Configurations;

public class ProcessedPaymentConfiguration : IEntityTypeConfiguration<ProcessedPayment>
{
    public void Configure(EntityTypeBuilder<ProcessedPayment> builder)
    {
        builder.ToTable("processed_payments");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.OrderId).IsRequired();
        builder.HasIndex(p => p.OrderId).IsUnique();        // ← exactly-once гарантия

        builder.Property(p => p.AccountId).IsRequired();
        builder.Property(p => p.Amount).HasColumnType("numeric(18,2)").IsRequired();
        builder.Property(p => p.Result).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(p => p.FailureReason).HasMaxLength(500);
        builder.Property(p => p.ProcessedAt).IsRequired();
    }
}