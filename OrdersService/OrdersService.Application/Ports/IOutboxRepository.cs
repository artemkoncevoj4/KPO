namespace OrdersService.Application.Ports;


public sealed record OutboxMessage(
        Guid MessageId,
        string Type,
        string Payload,
        DateTime ArrivedAt
    );

public interface IOutboxRepository
{
    Task AddAsync(OutboxMessage message, CancellationToken ct);
}