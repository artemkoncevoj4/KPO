using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PaymentsService.Domain.Entities;

namespace PaymentsService.Infrastructure.Persistence.Configurations;

public class ProcessedPaymentConfiguration : IEntityTypeConfiguration<ProcessedPayment>
{
    public void Configure(EntityTypeBuilder<ProcessedPayment> builder)
    {
        builder.ToTable("processed_payments");
        builder.HasKey(p => p.Id).HasName("pk_processed_payments");

        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.OrderId).HasColumnName("order_id").IsRequired();
        builder.Property(p => p.AccountId).HasColumnName("account_id").IsRequired();
        builder.Property(p => p.Amount).HasColumnName("amount").HasColumnType("numeric(18,2)").IsRequired();
        builder.Property(p => p.Result).HasColumnName("result").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(p => p.FailureReason).HasColumnName("failure_reason").HasMaxLength(500);
        builder.Property(p => p.ProcessedAt).HasColumnName("processed_at").IsRequired();

        // UNIQUE — exactly-once по order_id
        builder.HasIndex(p => p.OrderId).IsUnique().HasDatabaseName("ux_processed_payments_order_id");
    }
}