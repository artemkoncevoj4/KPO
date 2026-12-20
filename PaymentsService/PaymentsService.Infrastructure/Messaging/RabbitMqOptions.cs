namespace PaymentsService.Infrastructure.Messaging;

/// <summary>Настройки подключения к RabbitMQ и имена очередей/маршрутов.</summary>
public class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string User { get; set; } = "guest";
    public string Password { get; set; } = "guest";

    public string Exchange { get; set; } = "payments";

    /// <summary>Очередь входящих сообщений от Orders.</summary>
    public string OrderPaymentRequestedQueue { get; set; } = "orders.payment.requested";

    /// <summary>Routing key для входящих.</summary>
    public string OrderPaymentRequestedRoutingKey { get; set; } = "orders.payment.requested";

    /// <summary>Routing key для исходящих результатов.</summary>
    public string PaymentProcessedRoutingKey { get; set; } = "payments.payment.processed";
}