using PaymentsService.Domain.Enums;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Entities;

/// <summary>
/// Платёж — бизнес-сущность, представляющая попытку клиента оплатить заказ.
/// Создаётся только через <see cref="Create"/>; изменение состояния —
/// только через методы-переходы (<see cref="MarkProcessing"/>, <see cref="MarkCompleted"/> и т.д.).
/// </summary>
public class Payment
{
    /// <summary>Уникальный идентификатор платежа.</summary>
    public Guid Id { get; private set; }

    /// <summary>Идентификатор клиента, инициировавшего платёж.</summary>
    public Guid CustomerId { get; private set; }

    /// <summary>
    /// Идентификатор заказа в сервисе заказов. Мягкая ссылка без внешнего ключа:
    /// заказы живут в отдельном микросервисе со своей БД.
    /// </summary>
    public Guid OrderId { get; private set; }

    /// <summary>Сумма платежа в единицах валюты (например, <c>100.50</c> USD).</summary>
    public decimal Amount { get; private set; }

    /// <summary>Код валюты по ISO 4217 — три заглавные буквы (например, <c>USD</c>).</summary>
    public string Currency { get; private set; } = null!;

    /// <summary>Способ оплаты, выбранный клиентом.</summary>
    public PaymentMethod Method { get; private set; }

    /// <summary>Текущий статус платежа.</summary>
    public PaymentStatus Status { get; private set; }

    /// <summary>
    /// Идентификатор транзакции во внешнем платёжном провайдере (Stripe, YooKassa и т.п.).
    /// Заполняется при переходе в <see cref="PaymentStatus.Completed"/>; до этого — <c>null</c>.
    /// </summary>
    public string? ExternalTransactionId { get; private set; }

    /// <summary>Причина неудачи, заполняется при переходе в <see cref="PaymentStatus.Failed"/>.</summary>
    public string? FailureReason { get; private set; }

    /// <summary>Момент создания платежа (UTC).</summary>
    public DateTime CreatedAt { get; private set; }

    /// <summary>Момент последнего изменения статуса (UTC).</summary>
    public DateTime? UpdatedAt { get; private set; }

    /// <summary>Момент успешного завершения платежа (UTC).</summary>
    public DateTime? CompletedAt { get; private set; }

    /// <summary>Конструктор для EF Core. В коде приложения используйте <see cref="Create"/>.</summary>
    private Payment() { }

    /// <summary>
    /// Создаёт новый платёж в статусе <see cref="PaymentStatus.Pending"/>.
    /// Единственный допустимый способ получить валидный экземпляр.
    /// </summary>
    /// <param name="customerId">Идентификатор клиента; не может быть <see cref="Guid.Empty"/>.</param>
    /// <param name="orderId">Идентификатор заказа; не может быть <see cref="Guid.Empty"/>.</param>
    /// <param name="amount">Сумма платежа; должна быть строго больше нуля.</param>
    /// <param name="currency">Код валюты ISO 4217 (три буквы); приводится к верхнему регистру.</param>
    /// <param name="method">Способ оплаты.</param>
    /// <returns>Новый платёж в статусе <see cref="PaymentStatus.Pending"/>.</returns>
    /// <exception cref="DomainException">
    /// Если <paramref name="customerId"/> или <paramref name="orderId"/> пусты,
    /// <paramref name="amount"/> не положителен, либо <paramref name="currency"/> не является
    /// трёхбуквенным кодом.
    /// </exception>
    public static Payment Create(
        Guid customerId,
        Guid orderId,
        decimal amount,
        string currency,
        PaymentMethod method)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("CustomerId is required.");
        if (orderId == Guid.Empty)
            throw new DomainException("OrderId is required.");
        if (amount <= 0)
            throw new DomainException("Amount must be positive.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
            throw new DomainException("Currency must be a 3-letter ISO code.");

        return new Payment
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            OrderId = orderId,
            Amount = amount,
            Currency = currency.ToUpperInvariant(),
            Method = method,
            Status = PaymentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Переводит платёж в <see cref="PaymentStatus.Processing"/> — платёж отправлен провайдеру.
    /// </summary>
    /// <exception cref="DomainException">
    /// Если текущий статус не <see cref="PaymentStatus.Pending"/>.
    /// </exception>
    public void MarkProcessing()
    {
        if (Status != PaymentStatus.Pending)
            throw new DomainException($"Cannot move to Processing from {Status}.");

        Status = PaymentStatus.Processing;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Завершает платёж: переводит в <see cref="PaymentStatus.Completed"/>
    /// и фиксирует идентификатор транзакции у провайдера.
    /// </summary>
    /// <param name="externalTransactionId">Идентификатор транзакции у провайдера; обязателен.</param>
    /// <exception cref="DomainException">
    /// Если текущий статус не <see cref="PaymentStatus.Processing"/>,
    /// либо <paramref name="externalTransactionId"/> пуст.
    /// </exception>
    public void MarkCompleted(string externalTransactionId)
    {
        if (Status != PaymentStatus.Processing)
            throw new DomainException($"Cannot complete payment in status {Status}.");
        if (string.IsNullOrWhiteSpace(externalTransactionId))
            throw new DomainException("External transaction id is required.");

        Status = PaymentStatus.Completed;
        ExternalTransactionId = externalTransactionId;
        CompletedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Помечает платёж как неуспешный с указанием причины.
    /// </summary>
    /// <param name="reason">Причина неудачи; обязательна.</param>
    /// <exception cref="DomainException">
    /// Если текущий статус не <see cref="PaymentStatus.Processing"/>,
    /// либо <paramref name="reason"/> пуст.
    /// </exception>
    public void MarkFailed(string reason)
    {
        if (Status != PaymentStatus.Processing)
            throw new DomainException($"Cannot fail payment in status {Status}.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Failure reason is required.");

        Status = PaymentStatus.Failed;
        FailureReason = reason;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Отменяет платёж до отправки провайдеру.
    /// </summary>
    /// <exception cref="DomainException">
    /// Если текущий статус не <see cref="PaymentStatus.Pending"/>.
    /// </exception>
    public void Cancel()
    {
        if (Status != PaymentStatus.Pending)
            throw new DomainException($"Cannot cancel payment in status {Status}.");

        Status = PaymentStatus.Cancelled;
        UpdatedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Оформляет возврат средств по ранее завершённому платежу.
    /// </summary>
    /// <exception cref="DomainException">
    /// Если текущий статус не <see cref="PaymentStatus.Completed"/>.
    /// </exception>
    public void Refund()
    {
        if (Status != PaymentStatus.Completed)
            throw new DomainException($"Cannot refund payment in status {Status}.");

        Status = PaymentStatus.Refunded;
        UpdatedAt = DateTime.UtcNow;
    }
}