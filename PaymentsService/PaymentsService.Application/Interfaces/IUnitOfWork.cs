namespace PaymentsService.Application.Interfaces;

/// <summary>
/// Единица работы: подтверждает все накопленные изменения одной транзакцией.
/// Абстрагирует <c>DbContext.SaveChangesAsync</c>, чтобы Application не зависел от EF Core.
/// </summary>
public interface IUnitOfWork
{
    /// <summary>Сохраняет все изменения, сделанные в рамках текущего сценария.</summary>
    /// <param name="ct">Токен отмены.</param>
    Task SaveChangesAsync(CancellationToken ct = default);
}