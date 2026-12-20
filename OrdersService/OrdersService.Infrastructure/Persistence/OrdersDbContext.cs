using OrdersService.Application.Ports;
using Microsoft.EntityFrameworkCore;
using OrdersService.Domain.Entities;
using OrdersService.Infrastructure.Persistence.Entities;

namespace OrdersService.Infrastructure.Persistence;

public sealed class OrdersDbContext : DbContext
{
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OutboxMessageEntity> Outbox => Set<OutboxMessageEntity>();

    public OrdersDbContext(DbContextOptions<OrdersDbContext> options) : base(options) {}

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OrdersDbContext).Assembly);
}