// PaymentsService.Application/Services/CompletePaymentService.cs
using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;

namespace PaymentsService.Application.Services;

public class CompletePaymentService
{
    private readonly IPaymentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;

    public CompletePaymentService(IPaymentRepository repository, IUnitOfWork unitOfWork)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
    }

    public async Task<PaymentDto> HandleAsync(Guid paymentId, string externalTransactionId, CancellationToken ct)
    {
        var payment = await _repository.GetByIdAsync(paymentId, ct)
            ?? throw new InvalidOperationException($"Payment {paymentId} not found.");

        // Домен сам проверит, что переход Processing → Completed допустим
        payment.MarkCompleted(externalTransactionId);

        await _repository.UpdateAsync(payment, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return PaymentDto.From(payment);
    }
}