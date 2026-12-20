using OrdersService.Application.Ports;
using OrdersService.Infrastructure.Persistence.Entities;

namespace OrdersService.Infrastructure.Persistence;

public sealed class OutboxRepository : IOutboxRepository
{
    private readonly OrdersDbContext _db;
    public OutboxRepository(OrdersDbContext db) => _db = db;

    public async Task AddAsync(OutboxMessage message, CancellationToken ct)
        => await _db.Outbox.AddAsync(new OutboxMessageEntity
        {
            MessageId = message.MessageId,
            Type = message.Type,
            Payload = message.Payload,
            ArrivedAt = message.ArrivedAt
        }, ct);
}