using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;

namespace PaymentsService.Application.Services;

/// <summary>
/// Сценарий перевода платежа в <see cref="Domain.Enums.PaymentStatus.Processing"/> —
/// платёж отправлен провайдеру.
/// </summary>
public class ProcessPaymentService
{
    private readonly IPaymentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public ProcessPaymentService(IPaymentRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    /// <summary>Переводит платёж в статус Processing.</summary>
    /// <param name="paymentId">Идентификатор платежа.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>DTO обновлённого платежа.</returns>
    /// <exception cref="InvalidOperationException">Если платёж не найден.</exception>
    /// <exception cref="Domain.Exceptions.DomainException">Если текущий статус не Pending.</exception>
    public async Task<PaymentDto> HandleAsync(Guid paymentId, CancellationToken ct)
    {
        var payment = await _repository.GetByIdAsync(paymentId, ct)
            ?? throw new InvalidOperationException($"Payment {paymentId} not found.");

        payment.MarkProcessing();

        await _repository.UpdateAsync(payment, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return PaymentDto.From(payment);
    }
}