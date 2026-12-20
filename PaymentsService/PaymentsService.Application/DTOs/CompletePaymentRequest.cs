namespace PaymentsService.Application.DTOs;

/// <summary>Запрос на завершение платежа — приходит из вебхука провайдера или из админки.</summary>
/// <param name="ExternalTransactionId">Идентификатор транзакции у провайдера.</param>
public record CompletePaymentRequest(string ExternalTransactionId);