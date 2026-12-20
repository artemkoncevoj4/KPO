using OrdersService.Application.PaymentContract;
using OrdersService.Application.Ports;
using OrdersService.Domain.Exceptions;

namespace OrdersService.Application.UseCases;

public sealed class ProcessPaymentResultUseCase
{
    private readonly IOrderRepository _orders;
    private readonly IUnitOfWork _uow;

    public ProcessPaymentResultUseCase(IOrderRepository orders, IUnitOfWork uow)
    {
        _orders = orders;
        _uow = uow;
    }

    /// <summary>
    /// Обрабатывает событие о результате оплаты.
    /// </summary>
    public Task ExecuteAsync(PaymentResult payload, CancellationToken ct)
    {
        return _uow.ExecuteInTransactionAsync(async func =>
        {
            var order = await _orders.GetByIdAsync(payload.OrderId, func)
                        ?? throw new OrderNotFoundException(payload.OrderId);

            var now = DateTime.UtcNow;

            if (payload.Success)
                order.MarkAsFinished(now);
            else
                order.MarkAsCancelled(now);

            await _orders.UpdateAsync(order, func);

            return true;
        }, ct);
    }
}