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
}