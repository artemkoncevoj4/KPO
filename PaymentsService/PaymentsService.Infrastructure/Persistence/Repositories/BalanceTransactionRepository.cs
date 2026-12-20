using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;

namespace PaymentsService.Infrastructure.Persistence.Repositories;

public class BalanceTransactionRepository : IBalanceTransactionRepository
{
    private readonly PaymentsDbContext _context;

    public BalanceTransactionRepository(PaymentsDbContext context) => _context = context;

    public async Task AddAsync(BalanceTransaction transaction, CancellationToken ct = default)
        => await _context.BalanceTransactions.AddAsync(transaction, ct);
}