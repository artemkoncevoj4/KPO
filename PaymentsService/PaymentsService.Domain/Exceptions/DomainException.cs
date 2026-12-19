namespace PaymentsService.Domain.Exceptions;

/// <summary>
/// Исключение, сигнализирующее о нарушении бизнес-правила (например, попытка
/// завершить платёж в статусе <c>Pending</c>). В отличие от системных исключений,
/// означает ошибку в данных или недопустимую операцию, а не сбой инфраструктуры.
/// </summary>
public class DomainException : Exception
{
    /// <summary>Создаёт доменное исключение с описанием нарушения.</summary>
    /// <param name="message">Человекочитаемое описание нарушения.</param>
    public DomainException(string message) : base(message) { }
}