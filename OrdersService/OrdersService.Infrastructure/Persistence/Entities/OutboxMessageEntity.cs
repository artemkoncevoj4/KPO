namespace OrdersService.Infrastructure.Persistence.Entities;

public sealed class OutboxMessageEntity
{
    public Guid MessageId { get; set; } = default!;
    public string Type { get; set; } = default!;
    public string Payload { get; set; } = default!;
    public DateTime ArrivedAt  { get; set; }

    public DateTime? PublishedAt { get; set; }

    public int RetryCount { get; set; }
    public string? LastError  { get; set; }
}