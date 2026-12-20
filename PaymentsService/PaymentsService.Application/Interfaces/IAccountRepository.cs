using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Interfaces;

/// <summary>
/// Контракт хранения счетов. Реализуется в Infrastructure поверх EF Core / PostgreSQL.
/// </summary>
public interface IAccountRepository
{
    /// <summary>Добавляет новый счёт.</summary>
    Task AddAsync(Account account, CancellationToken ct = default);

    /// <summary>Находит счёт по идентификатору.</summary>
    Task<Account?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Находит счёт по идентификатору пользователя.</summary>
    Task<Account?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

    /// <summary>Проверяет, существует ли счёт у пользователя.</summary>
    Task<bool> ExistsByUserIdAsync(Guid userId, CancellationToken ct = default);

    /// <summary>
    /// Атомарно списывает сумму со счёта (Compare-and-Swap на уровне БД).
    /// Реализация обязана выполнить один SQL:
    /// <c>UPDATE accounts SET balance = balance - @amount WHERE id = @id AND balance >= @amount</c>.
    /// </summary>
    /// <returns><c>true</c>, если списание прошло (затронута 1 строка); <c>false</c> — если средств недостаточно.</returns>
    Task<bool> TryDebitAsync(Guid accountId, decimal amount, CancellationToken ct = default);

    /// <summary>Помечает счёт изменённым. Фактическая запись — при <see cref="IUnitOfWork.SaveChangesAsync"/>.</summary>
    Task UpdateAsync(Account account, CancellationToken ct = default);
}