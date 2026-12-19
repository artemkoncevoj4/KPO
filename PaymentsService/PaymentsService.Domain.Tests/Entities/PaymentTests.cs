using PaymentsService.Domain.Entities;
using PaymentsService.Domain.Enums;
using PaymentsService.Domain.Exceptions;

namespace PaymentsService.Domain.Tests.Entities;

public class PaymentTests
{
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid OrderId    = Guid.NewGuid();

    // Фабрика валидного платежа — используется почти везде
    private static Payment ValidPayment() =>
        Payment.Create(CustomerId, OrderId, 100m, "USD", PaymentMethod.Card);

    // Привести платёж в нужный статус через легальные методы
    private static Payment PaymentInStatus(PaymentStatus status)
    {
        var p = ValidPayment();
        switch (status)
        {
            case PaymentStatus.Pending:    return p;
            case PaymentStatus.Processing: p.MarkProcessing(); return p;
            case PaymentStatus.Completed:  p.MarkProcessing(); p.MarkCompleted("tx-001"); return p;
            case PaymentStatus.Failed:     p.MarkProcessing(); p.MarkFailed("Card declined"); return p;
            case PaymentStatus.Cancelled:  p.Cancel(); return p;
            case PaymentStatus.Refunded:   p.MarkProcessing(); p.MarkCompleted("tx-001"); p.Refund(); return p;
            default: throw new ArgumentOutOfRangeException(nameof(status));
        }
    }

    // ---------- Create ----------

    [Fact]
    public void Create_WithValidData_StartsInPending()
    {
        var p = ValidPayment();

        Assert.NotEqual(Guid.Empty, p.Id);
        Assert.Equal(CustomerId, p.CustomerId);
        Assert.Equal(OrderId, p.OrderId);
        Assert.Equal(100m, p.Amount);
        Assert.Equal("USD", p.Currency);
        Assert.Equal(PaymentMethod.Card, p.Method);
        Assert.Equal(PaymentStatus.Pending, p.Status);
        Assert.NotEqual(default, p.CreatedAt);
        Assert.Null(p.CompletedAt);
    }

    [Fact]
    public void Create_WithLowercaseCurrency_UppercasesCurrency()
    {
        var p = Payment.Create(CustomerId, OrderId, 50m, "eur", PaymentMethod.Wallet);
        Assert.Equal("EUR", p.Currency);
    }

    [Fact]
    public void Create_WithEmptyCustomerId_Throws()
    {
        Assert.Throws<DomainException>(() =>
            Payment.Create(Guid.Empty, OrderId, 10m, "USD", PaymentMethod.Card));
    }

    [Fact]
    public void Create_WithEmptyOrderId_Throws()
    {
        Assert.Throws<DomainException>(() =>
            Payment.Create(CustomerId, Guid.Empty, 10m, "USD", PaymentMethod.Card));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100.50)]
    public void Create_WithNonPositiveAmount_Throws(decimal amount)
    {
        Assert.Throws<DomainException>(() =>
            Payment.Create(CustomerId, OrderId, amount, "USD", PaymentMethod.Card));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData(null)]
    public void Create_WithInvalidCurrency_Throws(string? currency)
    {
        Assert.Throws<DomainException>(() =>
            Payment.Create(CustomerId, OrderId, 10m, currency!, PaymentMethod.Card));
    }

    // ---------- MarkProcessing ----------

    [Fact]
    public void MarkProcessing_FromPending_SetsProcessing()
    {
        var p = ValidPayment();
        p.MarkProcessing();

        Assert.Equal(PaymentStatus.Processing, p.Status);
        Assert.NotNull(p.UpdatedAt);
    }

    [Theory]
    [InlineData(PaymentStatus.Processing)]
    [InlineData(PaymentStatus.Completed)]
    [InlineData(PaymentStatus.Failed)]
    [InlineData(PaymentStatus.Cancelled)]
    [InlineData(PaymentStatus.Refunded)]
    public void MarkProcessing_FromInvalidStatus_Throws(PaymentStatus from)
    {
        var p = PaymentInStatus(from);
        Assert.Throws<DomainException>(() => p.MarkProcessing());
    }

    // ---------- MarkCompleted ----------

    [Fact]
    public void MarkCompleted_FromProcessing_SetsCompleted()
    {
        var p = ValidPayment();
        p.MarkProcessing();
        p.MarkCompleted("tx-123");

        Assert.Equal(PaymentStatus.Completed, p.Status);
        Assert.Equal("tx-123", p.ExternalTransactionId);
        Assert.NotNull(p.CompletedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void MarkCompleted_WithEmptyTransactionId_Throws(string? txId)
    {
        var p = PaymentInStatus(PaymentStatus.Processing);
        Assert.Throws<DomainException>(() => p.MarkCompleted(txId!));
    }

    [Theory]
    [InlineData(PaymentStatus.Pending)]
    [InlineData(PaymentStatus.Completed)]
    [InlineData(PaymentStatus.Failed)]
    [InlineData(PaymentStatus.Cancelled)]
    [InlineData(PaymentStatus.Refunded)]
    public void MarkCompleted_FromInvalidStatus_Throws(PaymentStatus from)
    {
        var p = PaymentInStatus(from);
        Assert.Throws<DomainException>(() => p.MarkCompleted("tx-1"));
    }

    // ---------- MarkFailed ----------

    [Fact]
    public void MarkFailed_FromProcessing_SetsFailedWithReason()
    {
        var p = ValidPayment();
        p.MarkProcessing();
        p.MarkFailed("Insufficient funds");

        Assert.Equal(PaymentStatus.Failed, p.Status);
        Assert.Equal("Insufficient funds", p.FailureReason);
        Assert.NotNull(p.UpdatedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void MarkFailed_WithEmptyReason_Throws(string? reason)
    {
        var p = PaymentInStatus(PaymentStatus.Processing);
        Assert.Throws<DomainException>(() => p.MarkFailed(reason!));
    }

    [Theory]
    [InlineData(PaymentStatus.Pending)]
    [InlineData(PaymentStatus.Completed)]
    [InlineData(PaymentStatus.Failed)]
    [InlineData(PaymentStatus.Cancelled)]
    [InlineData(PaymentStatus.Refunded)]
    public void MarkFailed_FromInvalidStatus_Throws(PaymentStatus from)
    {
        var p = PaymentInStatus(from);
        Assert.Throws<DomainException>(() => p.MarkFailed("reason"));
    }

    // ---------- Cancel ----------

    [Fact]
    public void Cancel_FromPending_SetsCancelled()
    {
        var p = ValidPayment();
        p.Cancel();

        Assert.Equal(PaymentStatus.Cancelled, p.Status);
        Assert.NotNull(p.UpdatedAt);
    }

    [Theory]
    [InlineData(PaymentStatus.Processing)]
    [InlineData(PaymentStatus.Completed)]
    [InlineData(PaymentStatus.Failed)]
    [InlineData(PaymentStatus.Cancelled)]
    [InlineData(PaymentStatus.Refunded)]
    public void Cancel_FromInvalidStatus_Throws(PaymentStatus from)
    {
        var p = PaymentInStatus(from);
        Assert.Throws<DomainException>(() => p.Cancel());
    }

    // ---------- Refund ----------

    [Fact]
    public void Refund_FromCompleted_SetsRefunded()
    {
        var p = PaymentInStatus(PaymentStatus.Completed);
        p.Refund();

        Assert.Equal(PaymentStatus.Refunded, p.Status);
        Assert.NotNull(p.UpdatedAt);
    }

    [Theory]
    [InlineData(PaymentStatus.Pending)]
    [InlineData(PaymentStatus.Processing)]
    [InlineData(PaymentStatus.Failed)]
    [InlineData(PaymentStatus.Cancelled)]
    [InlineData(PaymentStatus.Refunded)]
    public void Refund_FromInvalidStatus_Throws(PaymentStatus from)
    {
        var p = PaymentInStatus(from);
        Assert.Throws<DomainException>(() => p.Refund());
    }
}