using Microsoft.EntityFrameworkCore;
using OrdersService.Application.Ports;
using OrdersService.Domain.Entities;

namespace OrdersService.Infrastructure.Persistence;

public sealed class OrderRepository : IOrderRepository
{
    private readonly OrdersDbContext _db;
    public OrderRepository(OrdersDbContext db) => _db = db;

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct)
        => _db.Orders.FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<IReadOnlyList<Order>> ListByUserAsync(
        Guid userId, int limit, int offset, CancellationToken ct)
        => await _db.Orders
            .AsNoTracking()
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.CreatedAt)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(ct);

    public async Task AddAsync(Order order, CancellationToken ct)
        => await _db.Orders.AddAsync(order, ct);

    public Task UpdateAsync(Order order, CancellationToken ct)
    {
        if (_db.Entry(order).State == EntityState.Detached)
            _db.Orders.Update(order);
        return Task.CompletedTask;
    }
}