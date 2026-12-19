using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Interfaces;

/// <summary>
/// Контракт хранения платежей. Реализуется в слое Infrastructure
/// (например, поверх EF Core и PostgreSQL).
/// </summary>
public interface IPaymentRepository
{
    /// <summary>Добавляет новый платёж в хранилище.</summary>
    /// <param name="payment">Платёж для сохранения. Должен быть валидным экземпляром из <see cref="Payment.Create"/>.</param>
    /// <param name="ct">Токен отмены.</param>
    Task AddAsync(Payment payment, CancellationToken ct = default);

    /// <summary>Находит платёж по идентификатору.</summary>
    /// <param name="id">Идентификатор платежа.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>Платёж или <c>null</c>, если не найден.</returns>
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Помечает существующий платёж как изменённый. Фактическая запись произойдёт при <see cref="IUnitOfWork.SaveChangesAsync"/>.</summary>
    /// <param name="payment">Изменённый платёж.</param>
    /// <param name="ct">Токен отмены.</param>
    Task UpdateAsync(Payment payment, CancellationToken ct = default);
}