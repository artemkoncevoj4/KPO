using System.Text.Json;
using OrdersService.Application.Commands;
using OrdersService.Application.Dtos;
using OrdersService.Application.PaymentContract;
using OrdersService.Application.Ports;
using OrdersService.Domain.Entities;

namespace OrdersService.Application.UseCases;

public sealed class CreateOrderUseCase
{
    private readonly IOrderRepository _orders;
    private readonly IOutboxRepository _outbox;
    private readonly IUnitOfWork _uow;
    private readonly IIdGenerator _ids;

    public CreateOrderUseCase(
        IOrderRepository orders,
        IOutboxRepository outbox,
        IUnitOfWork uow,
        IIdGenerator ids)
    {
        _orders = orders;
        _outbox = outbox;
        _uow = uow;
        _ids = ids;
    }

    public Task<OrderDto> ExecuteAsync(CreateOrderCommand cmd, CancellationToken ct)
    {
        return _uow.ExecuteInTransactionAsync(async tx =>
        {
            var now = DateTime.UtcNow;

            var order = new Order(_ids.NewId(), cmd.UserId, cmd.Amount, cmd.Description, now);

            await _orders.AddAsync(order, tx);

           var payload = JsonSerializer.Serialize(new PaymentRequest
            {
                MessageId  = _ids.NewId(),
                OrderId    = order.Id,
                UserId     = order.UserId,
                Amount     = order.Amount,
                OccurredAt = now
            });

            await _outbox.AddAsync(new OutboxMessage(
                MessageId:  _ids.NewId(),              // ключ дедупликации
                Type:       PaymentEventTypes.PaymentRequested,
                Payload:    payload,
                ArrivedAt: now), tx);

            return order.ToDto();
        }, ct);
    }
}