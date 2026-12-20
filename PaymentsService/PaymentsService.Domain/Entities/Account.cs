using PaymentsService.Domain.Enums;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Entities;

/// <summary>
/// Счёт пользователя в «ВышМаркете». У каждого пользователя ровно один счёт.
/// Создаётся через <see cref="Create"/>; баланс меняется только через
/// <see cref="Deposit"/> и <see cref="Debit"/>.
/// </summary>
public class Account
{
    /// <summary>Идентификатор счёта.</summary>
    public Guid Id { get; private set; }

    /// <summary>Идентификатор владельца (приходит из заголовка <c>X-User-Id</c>). Уникален.</summary>
    public Guid UserId { get; private set; }

    /// <summary>Текущий баланс в единицах валюты. Не может быть отрицательным.</summary>
    public decimal Balance { get; private set; }

    /// <summary>Момент создания счёта (UTC).</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Момент последнего изменения баланса (UTC).</summary>
    public DateTime? UpdatedAt { get; private set; }

    /// <summary>Конструктор для EF Core. В коде приложения используйте <see cref="Create"/>.</summary>
    private Account() { }

    /// <summary>
    /// Создаёт счёт для пользователя с нулевым балансом.
    /// </summary>
    /// <param name="userId">Идентификатор пользователя; не может быть <see cref="Guid.Empty"/>.</param>
    /// <returns>Новый счёт с нулевым балансом.</returns>
    /// <exception cref="DomainException">Если <paramref name="userId"/> пуст.</exception>
    public static Account Create(Guid userId)
    {
        if (userId == Guid.Empty)
            throw new DomainException("UserId is required.");

        return new Account
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            Balance = 0m,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>Пополняет счёт на указанную сумму.</summary>
    /// <param name="amount">Сумма пополнения; должна быть строго больше нуля.</param>
    /// <exception cref="DomainException">Если <paramref name="amount"/> не положителен.</exception>
    public void Deposit(decimal amount)
    {
        if (amount <= 0)
            throw new DomainException("Deposit amount must be positive.");

        Balance += amount;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Проверяет, достаточно ли средств для списания. Не изменяет состояние.
    /// Используется в сценарии оплаты, чтобы отличить «успех» от «недостаточно средств»
    /// без выбрасывания исключения.
    /// </summary>
    /// <param name="amount">Сумма к списанию.</param>
    /// <returns><c>true</c>, если на счёте достаточно средств.</returns>
    public bool CanDebit(decimal amount) => amount > 0 && Balance >= amount;

    /// <summary>
    /// Списывает сумму со счёта.
    /// </summary>
    /// <param name="amount">Сумма списания; должна быть строго больше нуля и не превышать баланс.</param>
    /// <exception cref="DomainException">
    /// Если <paramref name="amount"/> не положителен или превышает баланс.
    /// </exception>
    public void Debit(decimal amount)
    {
        if (amount <= 0)
            throw new DomainException("Debit amount must be positive.");
        if (Balance < amount)
            throw new DomainException($"Insufficient funds: balance {Balance}, required {amount}.");

        Balance -= amount;
        UpdatedAt = DateTime.UtcNow;
    }
}