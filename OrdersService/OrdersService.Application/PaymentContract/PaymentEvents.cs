using System.Text.Json.Serialization;

namespace OrdersService.Application.PaymentContract;

public static class PaymentEventTypes
{
    public const string PaymentRequested = "orders.payment.requested";
    public const string PaymentResult    = "payments.payment.processed";
}

public sealed record PaymentRequest
{
    [JsonPropertyName("messageId")]  public Guid MessageId { get; init; }
    [JsonPropertyName("orderId")]    public Guid OrderId { get; init; }
    [JsonPropertyName("userId")]     public Guid UserId { get; init; }
    [JsonPropertyName("amount")]     public decimal Amount { get; init; }
    [JsonPropertyName("occurredAt")] public DateTime OccurredAt { get; init; }
}

public sealed record PaymentResult
{
    [JsonPropertyName("messageId")]  public Guid MessageId { get; init; }
    [JsonPropertyName("orderId")]    public Guid OrderId { get; init; }
    [JsonPropertyName("result")]     public string Result { get; init; } = null!;   // "Success" | "Failed"
    [JsonPropertyName("reason")]     public string? Reason { get; init; }
    [JsonPropertyName("occurredAt")] public DateTime OccurredAt { get; init; }

    [JsonIgnore] public bool Success => string.Equals(Result, "Success", StringComparison.OrdinalIgnoreCase);
}