namespace PaymentsService.Application.Interfaces;

/// <summary>
/// Единица работы: подтверждает изменения и предоставляет явные транзакции.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Сохраняет все накопленные изменения одной транзакцией (стандартный <c>SaveChanges</c>).</summary>
    Task SaveChangesAsync(CancellationToken ct = default);

    /// <summary>
    /// Выполняет <paramref name="action"/> в одной явной транзакции БД.
    /// Внутри действия можно выполнять raw-SQL (например, CAS-списание),
    /// которые должны откатиться при любой ошибке.
    /// </summary>
    Task ExecuteInTransactionAsync(Func<CancellationToken, Task> action, CancellationToken ct = default);
}