using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrdersService.Domain.Entities;
using OrdersService.Domain.ValueObjects;

namespace OrdersService.Infrastructure.Persistence.Configurations;

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.ToTable("orders");
        b.HasKey(x => x.Id);

        b.Property(x => x.Id)
            .HasColumnName("id")
            .HasMaxLength(36)
            .IsRequired();

        b.Property(x => x.UserId)
            .HasColumnName("user_id")
            .HasMaxLength(64)
            .IsRequired();

        b.Property(x => x.Amount)
            .HasColumnName("amount")
            .HasPrecision(18, 2)
            .IsRequired();

        b.Property(x => x.Description)
            .HasColumnName("description")
            .HasMaxLength(1024)
            .IsRequired();

        b.Property(x => x.Status)
            .HasColumnName("status")
            .HasConversion(
                v => v.ToString(),
                v => OrderStatusExtensions.FromString(v))
            .HasMaxLength(16)
            .IsRequired();

        b.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        b.Property(x => x.UpdatedAt).HasColumnName("updated_at").IsRequired();

        b.HasIndex(x => new { x.UserId, x.CreatedAt })
            .HasDatabaseName("ix_orders_user_id_created_at")
            .IsDescending(false, true);
    }
}