using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Interfaces;

/// <summary>Контракт хранения фактов обработки оплат заказов.</summary>
public interface IProcessedPaymentRepository
{
    /// <summary>Добавляет запись об обработке оплаты.</summary>
    Task AddAsync(ProcessedPayment payment, CancellationToken ct = default);

    /// <summary>Проверяет, был ли уже обработан платёж по заказу.</summary>
    Task<bool> ExistsByOrderIdAsync(Guid orderId, CancellationToken ct = default);
}