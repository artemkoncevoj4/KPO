using OrdersService.Application.Ports;

namespace OrdersService.Infrastructure.Persistence;

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly OrdersDbContext _db;
    public EfUnitOfWork(OrdersDbContext db) => _db = db;

    public async Task<T> ExecuteInTransactionAsync<T>(
        Func<CancellationToken, Task<T>> operation, CancellationToken ct)
    {
        if (_db.Database.CurrentTransaction is not null)
            return await operation(ct);

        await using var tx = await _db.Database.BeginTransactionAsync(ct);
        try
        {
            var result = await operation(ct);
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
            return result;
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
}