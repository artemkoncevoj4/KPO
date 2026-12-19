using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;

namespace PaymentsService.Application.Services;

/// <summary>
/// Сценарий использования: завершить платёж после успешного ответа провайдера.
/// </summary>
public class CompletePaymentService
{
    private readonly IPaymentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    /// <summary>Создаёт сервис с зависимостями, внедряемыми через DI.</summary>
    public CompletePaymentService(IPaymentRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Переводит платёж в статус <see cref="Domain.Enums.PaymentStatus.Completed"/>
    /// и фиксирует идентификатор транзакции у провайдера.
    /// </summary>
    /// <param name="paymentId">Идентификатор платежа.</param>
    /// <param name="externalTransactionId">Идентификатор транзакции у провайдера; обязателен.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>DTO обновлённого платежа.</returns>
    /// <exception cref="InvalidOperationException">Если платёж с указанным идентификатором не найден.</exception>
    /// <exception cref="Domain.Exceptions.DomainException">
    /// Если текущий статус платежа не позволяет завершение (не <c>Processing</c>)
    /// или <paramref name="externalTransactionId"/> пуст.
    /// </exception>
    public async Task<PaymentDto> HandleAsync(
        Guid paymentId,
        string externalTransactionId,
        CancellationToken ct)
    {
        var payment = await _repository.GetByIdAsync(paymentId, ct)
            ?? throw new InvalidOperationException($"Payment {paymentId} not found.");

        // Переход статуса валидируется в домене
        payment.MarkCompleted(externalTransactionId);

        await _repository.UpdateAsync(payment, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return PaymentDto.From(payment);
    }
}