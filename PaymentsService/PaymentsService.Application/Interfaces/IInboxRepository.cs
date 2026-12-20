using PaymentsService.Domain.Entities;

namespace PaymentsService.Application.Interfaces;

/// <summary>Контракт хранения входящих сообщений (Inbox) для дедупликации.</summary>
public interface IInboxRepository
{
    /// <summary>Добавляет запись о полученном сообщении. Повторная вставка того же <c>MessageId</c> должна упасть на уникальном ключе.</summary>
    Task AddAsync(InboxMessage message, CancellationToken ct = default);

    /// <summary>Проверяет, было ли уже получено сообщение с таким <c>MessageId</c>.</summary>
    Task<bool> ExistsAsync(Guid messageId, CancellationToken ct = default);
}