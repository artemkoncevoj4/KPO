namespace PaymentsService.Domain.Enums;

/// <summary>Результат обработки запроса на оплату заказа.</summary>
public enum PaymentResult
{
    /// <summary>Деньги успешно списаны.</summary>
    Success,

    /// <summary>Оплата не выполнена (недостаточно средств, счёт не найден и т.п.).</summary>
    Failed
}