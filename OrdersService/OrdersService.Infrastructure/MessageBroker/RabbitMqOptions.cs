namespace OrdersService.Infrastructure.MessageBroker;

/// <summary>Настройки RabbitMQ. Секция "RabbitMq" в appsettings.json.</summary>
public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 5672;
    public string User { get; set; } = "guest";
    public string Password { get; set; } = "guest";

    /// <summary>Exchange, общий для обоих сервисов (topic, durable).</summary>
    public string Exchange { get; set; } = "payments";

    /// <summary>Очередь, куда Payments шлёт результат оплаты; её слушает Orders.</summary>
    public string PaymentResultQueue { get; set; } = "payments.payment.processed";

    /// <summary>Routing key, которым Orders биндит свою очередь результата.</summary>
    public string PaymentResultRoutingKey { get; set; } = "payments.payment.processed";

    /// <summary>Routing key, которым Orders шлёт запрос на оплату (совпадает с Type в Outbox).</summary>
    public string PaymentRequestRoutingKey { get; set; } = "orders.payment.requested";
}