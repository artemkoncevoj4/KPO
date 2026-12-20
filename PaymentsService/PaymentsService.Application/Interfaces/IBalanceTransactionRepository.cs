using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Interfaces;

/// <summary>Контракт хранения записей ledger.</summary>
public interface IBalanceTransactionRepository
{
    /// <summary>Добавляет запись о движении средств.</summary>
    Task AddAsync(BalanceTransaction transaction, CancellationToken ct = default);
}