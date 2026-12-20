using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;

namespace PaymentsService.Application.Services;

/// <summary>Сценарий получения платежа по идентификатору.</summary>
public class GetPaymentByIdService
{
    private readonly IPaymentRepository _repository;

    public GetPaymentByIdService(IPaymentRepository repository) => _repository = repository;

    /// <summary>Возвращает платёж по идентификатору.</summary>
    /// <param name="id">Идентификатор платежа.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>DTO платежа или <c>null</c>, если не найден.</returns>
    public async Task<PaymentDto?> HandleAsync(Guid id, CancellationToken ct)
    {
        var payment = await _repository.GetByIdAsync(id, ct);
        return payment is null ? null : PaymentDto.From(payment);
    }
}