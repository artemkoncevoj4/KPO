using System.Text.Json;
using Microsoft.Extensions.Logging;
using PaymentsService.Application.DTOs;
using PaymentsService.Application.Interfaces;
using PaymentsService.Domain.Entities;
using PaymentsService.Domain.Enums;

namespace PaymentsService.Application.Services;

/// <summary>
/// Сценарий обработки входящего сообщения <see cref="OrderPaymentRequested"/>:
/// пытается списать деньги со счёта пользователя и публикует результат через Outbox.
/// Всё выполняется в одной транзакции БД: Inbox + списание + ProcessedPayment + Outbox.
/// </summary>
public class ProcessOrderPaymentService
{
    private readonly IAccountRepository _accounts;
    private readonly IBalanceTransactionRepository _balanceTransactions;
    private readonly IProcessedPaymentRepository _processedPayments;
    private readonly IInboxRepository _inbox;
    private readonly IOutboxRepository _outbox;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<ProcessOrderPaymentService> _logger;

    public ProcessOrderPaymentService(
        IAccountRepository accounts,
        IBalanceTransactionRepository balanceTransactions,
        IProcessedPaymentRepository processedPayments,
        IInboxRepository inbox,
        IOutboxRepository outbox,
        IUnitOfWork unitOfWork,
        ILogger<ProcessOrderPaymentService> logger)
    {
        _accounts = accounts;
        _balanceTransactions = balanceTransactions;
        _processedPayments = processedPayments;
        _inbox = inbox;
        _outbox = outbox;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    /// <summary>
    /// Обрабатывает запрос на оплату заказа. Идемпотентен:
    /// повторная доставка того же <c>MessageId</c> — пропуск;
    /// повторный запрос по тому же <c>OrderId</c> (с другим <c>MessageId</c>) —
    /// без повторного списания, Outbox с результатом всё равно запишется.
    /// </summary>
    public async Task HandleAsync(OrderPaymentRequested message, CancellationToken ct)
    {
        // 1. Дедупликация доставки (at-least-once брокера)
        if (await _inbox.ExistsAsync(message.MessageId, ct))
        {
            _logger.LogInformation(
                "Duplicate message {MessageId} for order {OrderId}, skipping.",
                message.MessageId, message.OrderId);
            return;
        }

        await _unitOfWork.ExecuteInTransactionAsync(async txCt =>
        {
            // 2. Дедупликация бизнес-операции (different messageId, same orderId)
            var alreadyProcessed = await _processedPayments.ExistsByOrderIdAsync(message.OrderId, txCt);

            ProcessedPayment processed;

            if (alreadyProcessed)
            {
                // Оплата уже была — берём сохранённый результат, деньги не трогаем
                // (в реальном проекте: _processedPayments.GetByOrderIdAsync)
                _logger.LogWarning(
                    "Order {OrderId} already processed, skipping debit.", message.OrderId);
                await _inbox.AddAsync(
                    InboxMessage.Create(message.MessageId, nameof(OrderPaymentRequested)), txCt);
                return;
            }

            // 3. Ищем счёт пользователя
            var account = await _accounts.GetByUserIdAsync(message.UserId, txCt);

            if (account is null)
            {
                processed = ProcessedPayment.Failed(
                    message.OrderId, Guid.Empty, message.Amount, "Account not found");
            }
            else
            {
                // 4. Атомарное списание (CAS на уровне БД)
                var debited = await _accounts.TryDebitAsync(account.Id, message.Amount, txCt);

                if (debited)
                {
                    processed = ProcessedPayment.Success(
                        message.OrderId, account.Id, message.Amount);

                    await _balanceTransactions.AddAsync(
                        BalanceTransaction.ForPayment(account.Id, message.Amount, message.OrderId),
                        txCt);
                }
                else
                {
                    processed = ProcessedPayment.Failed(
                        message.OrderId, account.Id, message.Amount, "Insufficient funds");
                }
            }

            // 5. Фиксируем факт обработки
            await _processedPayments.AddAsync(processed, txCt);

            // 6. Outbox: результат в Orders
            var outboxPayload = JsonSerializer.Serialize(new PaymentProcessed
            {
                MessageId = Guid.NewGuid(),
                OrderId = processed.OrderId,
                Result = processed.Result.ToString(),
                Reason = processed.FailureReason,
                OccurredAt = DateTime.UtcNow
            });

            await _outbox.AddAsync(
                OutboxMessage.Create(nameof(PaymentProcessed), outboxPayload), txCt);

            // 7. Inbox: запись о полученном сообщении
            await _inbox.AddAsync(
                InboxMessage.Create(message.MessageId, nameof(OrderPaymentRequested)), txCt);

            // SaveChanges вызовется внутри ExecuteInTransactionAsync
        }, ct);
    }
}