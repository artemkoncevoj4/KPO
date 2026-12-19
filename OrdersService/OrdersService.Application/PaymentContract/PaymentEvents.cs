namespace OrdersService.Application.PaymentContract;

public static class PaymentEventTypes
{
    public const string PaymentRequested = "paymet.requested";
    public const string PaymentResult = "payment.result";
}

public sealed record PaymentRequest(
    Guid OrderId,
    Guid UserId,
    decimal Amount
);

public sealed record PaymentResult(
    Guid OrderId,
    bool Success,
    string? Reason = null
);