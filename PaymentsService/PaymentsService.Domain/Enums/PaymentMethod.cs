namespace PaymentsService.Domain.Enums;

/// <summary>Способ оплаты, выбранный клиентом.</summary>
public enum PaymentMethod
{
    /// <summary>Банковская карта.</summary>
    Card,

    /// <summary>Банковский перевод.</summary>
    BankTransfer,

    /// <summary>Электронный кошелёк.</summary>
    Wallet,

    /// <summary>Наличные (оплата при получении).</summary>
    Cash
}