using System.Text.Json.Serialization;

namespace PaymentsService.Application.DTOs;

/// <summary>
/// Входящее сообщение от OrdersService с запросом на оплату заказа.
/// </summary>
public record OrderPaymentRequested
{
    [JsonPropertyName("messageId")]
    public Guid MessageId { get; init; }

    [JsonPropertyName("orderId")]
    public Guid OrderId { get; init; }

    [JsonPropertyName("userId")]
    public Guid UserId { get; init; }

    [JsonPropertyName("amount")]
    public decimal Amount { get; init; }

    [JsonPropertyName("occurredAt")]
    public DateTime OccurredAt { get; init; }
}