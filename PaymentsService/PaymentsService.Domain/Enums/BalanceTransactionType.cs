namespace PaymentsService.Domain.Enums;

/// <summary>Тип операции по счёту.</summary>
public enum BalanceTransactionType
{
    /// <summary>Пополнение счёта.</summary>
    Deposit,

    /// <summary>Списание в счёт оплаты заказа.</summary>
    Payment
}