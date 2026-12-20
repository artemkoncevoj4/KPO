using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Interfaces;

/// <summary>Контракт хранения исходящих сообщений (Outbox).</summary>
public interface IOutboxRepository
{
    /// <summary>Добавляет исходящее сообщение для последующей публикации.</summary>
    Task AddAsync(OutboxMessage message, CancellationToken ct = default);
}