using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Services;

/// <summary>Сценарий: пополнить счёт пользователя.</summary>
public class DepositService
{
    private readonly IAccountRepository _accounts;
    private readonly IBalanceTransactionRepository _transactions;
    private readonly IUnitOfWork _unitOfWork;

    public DepositService(
        IAccountRepository accounts,
        IBalanceTransactionRepository transactions,
        IUnitOfWork unitOfWork)
    {
        _accounts = accounts;
        _transactions = transactions;
        _unitOfWork = unitOfWork;
    }

    /// <summary>Пополняет счёт пользователя на указанную сумму.</summary>
    /// <param name="userId">Идентификатор пользователя (из <c>X-User-Id</c>).</param>
    /// <param name="amount">Сумма пополнения.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Новый баланс.</returns>
    /// <exception cref="InvalidOperationException">Если счёт не найден.</exception>
    /// <exception cref="DomainException">Если сумма не положительна.</exception>
    public async Task<BalanceDto> HandleAsync(Guid userId, decimal amount, CancellationToken ct)
    {
        var account = await _accounts.GetByUserIdAsync(userId, ct)
            ?? throw new InvalidOperationException($"Account for user {userId} not found.");

        account.Deposit(amount);

        await _balanceTransactions.AddAsync(
            BalanceTransaction.ForDeposit(account.Id, amount), ct);
        await _accounts.UpdateAsync(account, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return new BalanceDto(account.Id, account.Balance);
    }

    // Зависимость внедряется, чтобы не забыть про ledger
    private IBalanceTransactionRepository _balanceTransactions => _transactions;
}