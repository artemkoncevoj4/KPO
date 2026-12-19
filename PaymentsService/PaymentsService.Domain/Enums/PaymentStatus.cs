namespace PaymentsService.Domain.Enums;

/// <summary>
/// Жизненный цикл платежа.
/// Переходы: <see cref="Pending"/> → <see cref="Processing"/> →
/// <see cref="Completed"/> / <see cref="Failed"/>;
/// <see cref="Pending"/> → <see cref="Cancelled"/>; <see cref="Completed"/> → <see cref="Refunded"/>.
/// </summary>
public enum PaymentStatus
{
    /// <summary>Платёж создан, ожидает отправки провайдеру.</summary>
    Pending,

    /// <summary>Платёж отправлен во внешний провайдер, ответ ещё не получен.</summary>
    Processing,

    /// <summary>Платёж успешно завершён.</summary>
    Completed,

    /// <summary>Платёж отклонён провайдером или завершился ошибкой.</summary>
    Failed,

    /// <summary>Платёж отменён клиентом до отправки провайдеру.</summary>
    Cancelled,

    /// <summary>Возврат средств по ранее завершённому платежу.</summary>
    Refunded
}