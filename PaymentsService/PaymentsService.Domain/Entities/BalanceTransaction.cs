using PaymentsService.Domain.Enums;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Entities;

/// <summary>
/// Запись о движении средств по счёту. Каждое пополнение и каждое списание
/// оставляют одну запись. Служит аудитом и альтернативой хранению баланса
/// «в лоб»: <c>SUM(Amount)</c> по всем записям счёта равен его балансу.
/// </summary>
public class BalanceTransaction
{
    /// <summary>Идентификатор записи.</summary>
    public Guid Id { get; private set; }

    /// <summary>Счёт, к которому относится операция.</summary>
    public Guid AccountId { get; private set; }

    /// <summary>Сумма со знаком: положительная для пополнения, отрицательная для списания.</summary>
    public decimal Amount { get; private set; }

    /// <summary>Тип операции.</summary>
    public BalanceTransactionType Type { get; private set; }

    /// <summary>Идентификатор заказа для операции списания; <c>null</c> для пополнения.</summary>
    public Guid? OrderId { get; private set; }

    /// <summary>Момент операции (UTC).</summary>
    public DateTime CreatedAt { get; private set; }

    private BalanceTransaction() { }

    /// <summary>Создаёт запись о пополнении счёта.</summary>
    /// <param name="accountId">Идентификатор счёта.</param>
    /// <param name="amount">Сумма пополнения; должна быть положительной.</param>
    public static BalanceTransaction ForDeposit(Guid accountId, decimal amount)
    {
        if (accountId == Guid.Empty)
            throw new DomainException("AccountId is required.");
        if (amount <= 0)
            throw new DomainException("Deposit amount must be positive.");

        return new BalanceTransaction
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Amount = amount,
            Type = BalanceTransactionType.Deposit,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>Создаёт запись о списании в счёт оплаты заказа.</summary>
    /// <param name="accountId">Идентификатор счёта.</param>
    /// <param name="amount">Сумма списания; должна быть положительной (в БД сохранится со знаком минус).</param>
    /// <param name="orderId">Идентификатор оплачиваемого заказа.</param>
    public static BalanceTransaction ForPayment(Guid accountId, decimal amount, Guid orderId)
    {
        if (accountId == Guid.Empty)
            throw new DomainException("AccountId is required.");
        if (orderId == Guid.Empty)
            throw new DomainException("OrderId is required.");
        if (amount <= 0)
            throw new DomainException("Payment amount must be positive.");

        return new BalanceTransaction
        {
            Id = Guid.NewGuid(),
            AccountId = accountId,
            Amount = -amount,
            Type = BalanceTransactionType.Payment,
            OrderId = orderId,
            CreatedAt = DateTime.UtcNow
        };
    }
}