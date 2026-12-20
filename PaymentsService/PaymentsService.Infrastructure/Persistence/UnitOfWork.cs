// PaymentsService.Infrastructure/Persistence/UnitOfWork.cs
using Microsoft.EntityFrameworkCore;
using PaymentsService.Application.Interfaces;

namespace PaymentsService.Infrastructure.Persistence;

/// <summary>
/// Реализация <see cref="IUnitOfWork"/> через <see cref="PaymentsDbContext"/>.
/// </summary>
public class UnitOfWork : IUnitOfWork
{
    private readonly PaymentsDbContext _context;

    public UnitOfWork(PaymentsDbContext context) => _context = context;

    public Task SaveChangesAsync(CancellationToken ct = default)
        => _context.SaveChangesAsync(ct);

    /// <summary>
    /// Открывает явную транзакцию, выполняет <paramref name="action"/>,
    /// делает SaveChanges и коммитит. При любой ошибке — откат.
    /// </summary>
    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action, CancellationToken ct = default)
    {
        // Если транзакция уже открыта (например, вложенный вызов) — используем текущую
        var existing = _context.Database.CurrentTransaction;

        if (existing is not null)
        {
            await action(ct);
            await _context.SaveChangesAsync(ct);
            return;
        }

        await using var tx = await _context.Database.BeginTransactionAsync(ct);
        try
        {
            await action(ct);
            await _context.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        }
        catch
        {
            await tx.RollbackAsync(ct);
            throw;
        }
    }
}