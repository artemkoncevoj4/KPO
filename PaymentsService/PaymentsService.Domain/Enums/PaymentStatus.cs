// PaymentsService.Domain/Enums/PaymentStatus.cs
namespace PaymentsService.Domain.Enums;

public enum PaymentStatus
{
    Pending,      // создан, ждёт обработки
    Processing,   // отправлен во внешний провайдер
    Completed,    // успешно завершён
    Failed,       // ошибка при обработке
    Cancelled,    // отменён до завершения
    Refunded      // возврат после Completed
}