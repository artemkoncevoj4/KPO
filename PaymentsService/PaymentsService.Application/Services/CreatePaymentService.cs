// PaymentsService.Application/Services/CreatePaymentService.cs
using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Services;

public class CreatePaymentService
{
    private readonly IPaymentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMessageBus _messageBus;

    public CreatePaymentService(
        IPaymentRepository repository,
        IUnitOfWork unitOfWork,
        IMessageBus messageBus)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _messageBus = messageBus;
    }

    public async Task<PaymentDto> HandleAsync(CreatePaymentRequest request, CancellationToken ct)
    {
        // 1. Домен: создать валидный Payment. Все инварианты — внутри Payment.Create.
        var payment = Payment.Create(
            request.CustomerId,
            request.OrderId,
            request.Amount,
            request.Currency,
            request.Method);

        // 2. Сохранить
        await _repository.AddAsync(payment, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        // 3. Опубликовать событие — чтобы OrdersService узнал о новом платеже //TODO Если публикация упадёт, запись уже в БД — это компромисс на старте
        await _messageBus.PublishAsync(new
        {
            payment.Id,
            payment.OrderId,
            payment.Amount,
            payment.Currency
        }, ct);

        // 4. Вернуть DTO
        return PaymentDto.From(payment);
    }
}