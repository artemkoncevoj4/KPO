// PaymentsService.Domain/Entities/Payment.cs
using PaymentsService.Domain.Enums;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Entities;

public class Payment
{
    // --- Свойства ---
    public Guid Id { get; private set; }
    public Guid CustomerId { get; private set; }          // кто платит
    public Guid OrderId { get; private set; }             // к какому заказу (без FK!)
    public decimal Amount { get; private set; }
    public string Currency { get; private set; } = null!; // ISO 4217, "USD"
    public PaymentMethod Method { get; private set; }
    public PaymentStatus Status { get; private set; }

    public string? ExternalTransactionId { get; private set; } // id от провайдера (Stripe и т.п.)
    public string? FailureReason { get; private set; }

    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    // --- Для EF Core ---
    private Payment() { } // EF создаст объект через рефлексию

    // --- Фабрика: единственный способ создать валидный платёж ---
    public static Payment Create(
        Guid customerId,
        Guid orderId,
        decimal amount,
        string currency,
        PaymentMethod method)
    {
        if (customerId == Guid.Empty)
            throw new DomainException("CustomerId is required.");
        if (orderId == Guid.Empty)
            throw new DomainException("OrderId is required.");
        if (amount <= 0)
            throw new DomainException("Amount must be positive.");
        if (string.IsNullOrWhiteSpace(currency) || currency.Length != 3)
            throw new DomainException("Currency must be a 3-letter ISO code.");

        return new Payment
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            OrderId = orderId,
            Amount = amount,
            Currency = currency.ToUpperInvariant(),
            Method = method,
            Status = PaymentStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
    }

    // --- Поведение: переходы статусов ---

    public void MarkProcessing()
    {
        if (Status != PaymentStatus.Pending)
            throw new DomainException(
                $"Cannot move to Processing from {Status}.");

        Status = PaymentStatus.Processing;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkCompleted(string externalTransactionId)
    {
        if (Status != PaymentStatus.Processing)
            throw new DomainException(
                $"Cannot complete payment in status {Status}.");
        if (string.IsNullOrWhiteSpace(externalTransactionId))
            throw new DomainException("External transaction id is required.");

        Status = PaymentStatus.Completed;
        ExternalTransactionId = externalTransactionId;
        CompletedAt = DateTime.UtcNow;
        UpdatedAt = DateTime.UtcNow;
    }

    public void MarkFailed(string reason)
    {
        if (Status != PaymentStatus.Processing)
            throw new DomainException(
                $"Cannot fail payment in status {Status}.");
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Failure reason is required.");

        Status = PaymentStatus.Failed;
        FailureReason = reason;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Cancel()
    {
        if (Status != PaymentStatus.Pending)
            throw new DomainException(
                $"Cannot cancel payment in status {Status}.");

        Status = PaymentStatus.Cancelled;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Refund()
    {
        if (Status != PaymentStatus.Completed)
            throw new DomainException(
                $"Cannot refund payment in status {Status}.");

        Status = PaymentStatus.Refunded;
        UpdatedAt = DateTime.UtcNow;
    }
}