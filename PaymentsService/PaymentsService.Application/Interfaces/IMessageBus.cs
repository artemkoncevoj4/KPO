namespace PaymentsService.Application.Interfaces;

/// <summary>
/// Контракт публикации сообщений во внешнюю шину (RabbitMQ, Kafka и т.п.).
/// Реализуется в слое Infrastructure.
/// </summary>
public interface IMessageBus
{
    /// <summary>Публикует сообщение в шину.</summary>
    /// <typeparam name="T">Тип сообщения.</typeparam>
    /// <param name="message">Сообщение для публикации.</param>
    /// <param name="ct">Токен отмены.</param>
    Task PublishAsync<T>(T message, CancellationToken ct = default) where T : class;
}