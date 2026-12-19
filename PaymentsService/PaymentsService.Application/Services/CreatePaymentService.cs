using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Services;

/// <summary>
/// Сценарий использования: создать новый платёж.
/// Оркестрирует домен (<see cref="Payment.Create"/>), сохранение и публикацию события.
/// </summary>
public class CreatePaymentService
{
    private readonly IPaymentRepository _repository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMessageBus _messageBus;

    /// <summary>Создаёт сервис с зависимостями, внедряемыми через DI.</summary>
    public CreatePaymentService(
        IPaymentRepository repository,
        IUnitOfWork unitOfWork,
        IMessageBus messageBus)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _messageBus = messageBus;
    }

    /// <summary>
    /// Создаёт платёж в статусе <see cref="Domain.Enums.PaymentStatus.Pending"/>,
    /// сохраняет его и публикует событие о создании.
    /// </summary>
    /// <param name="request">Данные для создания платежа.</param>
    /// <param name="ct">Токен отмены.</param>
    /// <returns>DTO созданного платежа.</returns>
    /// <exception cref="Domain.Exceptions.DomainException">
    /// Если входные данные нарушают инварианты <see cref="Payment.Create"/>
    /// (пустые идентификаторы, неположительная сумма, некорректная валюта).
    /// В этом случае в БД ничего не записывается и событие не публикуется.
    /// </exception>
    public async Task<PaymentDto> HandleAsync(CreatePaymentRequest request, CancellationToken ct)
    {
        // 1. Домен: валидация инвариантов внутри Payment.Create
        var payment = Payment.Create(
            request.CustomerId,
            request.OrderId,
            request.Amount,
            request.Currency,
            request.Method);

        // 2. Сохранить и подтвердить транзакцию
        await _repository.AddAsync(payment, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        // 3. Опубликовать событие — потребители (OrdersService) узнают о новом платеже
        await _messageBus.PublishAsync(new
        {
            payment.Id,
            payment.OrderId,
            payment.Amount,
            payment.Currency
        }, ct);

        // 4. Вернуть DTO для HTTP-ответа
        return PaymentDto.From(payment);
    }
}