using Microsoft.EntityFrameworkCore;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;

namespace PaymentsService.Infrastructure.Persistence.Repositories;

/// <summary>
/// Реализация <see cref="IAccountRepository"/> поверх EF Core.
/// <see cref="TryDebitAsync"/> выполняет атомарный CAS-апдейт одним SQL.
/// </summary>
public class AccountRepository : IAccountRepository
{
    private readonly PaymentsDbContext _context;

    public AccountRepository(PaymentsDbContext context) => _context = context;

    public async Task AddAsync(Account account, CancellationToken ct = default)
        => await _context.Accounts.AddAsync(account, ct);

    public async Task<Account?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _context.Accounts.FirstOrDefaultAsync(a => a.Id == id, ct);

    public async Task<Account?> GetByUserIdAsync(Guid userId, CancellationToken ct = default)
        => await _context.Accounts.FirstOrDefaultAsync(a => a.UserId == userId, ct);

    public Task<bool> ExistsByUserIdAsync(Guid userId, CancellationToken ct = default)
        => _context.Accounts.AnyAsync(a => a.UserId == userId, ct);

    /// <summary>
    /// Атомарное списание (Compare-and-Swap): один SQL-апдейт с проверкой
    /// <c>balance &gt;= amount</c>. Возвращает <c>true</c>, если строка обновлена.
    /// </summary>
    public async Task<bool> TryDebitAsync(Guid accountId, decimal amount, CancellationToken ct = default)
    {
        // EF Core 8+ умеет выполнять raw SQL через ExecuteSqlInterpolatedAsync,
        // возвращая количество затронутых строк.
        var affected = await _context.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE accounts
               SET balance    = balance - {amount},
                   updated_at = NOW()
             WHERE id = {accountId}
               AND balance >= {amount}
            """, ct);

        return affected == 1;
    }

    public Task UpdateAsync(Account account, CancellationToken ct = default)
    {
        _context.Accounts.Update(account);
        return Task.CompletedTask;
    }
}