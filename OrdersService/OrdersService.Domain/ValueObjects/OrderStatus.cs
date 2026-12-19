namespace OrdersService.Domain.ValueObjects;

public enum OrderStatus
{
    NEW,
    FINISHED,
    CANCELLED
}

public static class OrderStatusExtensions
{
    public static bool IsFinalStatus(this OrderStatus status) =>
        status is OrderStatus.FINISHED or OrderStatus.CANCELLED;

    public static string ToString(this OrderStatus status) => status switch
    {
        OrderStatus.NEW       => "NEW",
        OrderStatus.FINISHED  => "FINISHED",
        OrderStatus.CANCELLED => "CANCELLED",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, null)
    };

    public static OrderStatus FromString(string value) => value switch
    {
        "NEW"       => OrderStatus.NEW,
        "FINISHED"  => OrderStatus.FINISHED,
        "CANCELLED" => OrderStatus.CANCELLED,
        _ => throw new ArgumentException($"Unknown order status: {value}", nameof(value))
    };
}