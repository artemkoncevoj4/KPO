using OrdersService.Domain.Exceptions;
using OrdersService.Domain.ValueObjects;

namespace OrdersService.Domain.Entities;

/// <summary>
/// Заказ
/// </summary>
public sealed class Order
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public double Amount { get; private set; }
    public string? Description { get; private set; }
    public OrderStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private Order() {}

    public Order(
        Guid id,
        Guid userId,
        double amount,
        string? description,
        OrderStatus status,
        DateTime createdAt) 
    {
        if (amount <= 0) {
            throw new InvalidAmountException();
        }
        Id = id;
        UserId = userId;
        Amount = amount;
        Description = description;
        Status = status;
        CreatedAt = createdAt;
        UpdatedAt = createdAt;
    }

    // Восстановить из бд
    public static Order Restore(
        Guid id,
        Guid userId,
        double amount,
        string? description,
        OrderStatus status,
        DateTime createdAt,
        DateTime updatedAt)
    {
        return new Order
        {
            Id = id,
            UserId = userId,
            Amount = amount,
            Description = description,
            Status = status,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt
        };
    }

    public void MarkAsFinished(DateTime now) => Transition(OrderStatus.FINISHED, now);

    public void MarkAsCancelled(DateTime now) => Transition(OrderStatus.CANCELLED, now);

    private void Transition(OrderStatus target, DateTime now)
    {
        if (!target.IsFinalStatus())
            throw new InvalidStatusTransitionException(Status, target);

        if (Status.IsFinalStatus())
        {
            if (Status == target)
                return;
            throw new StatusConflictException(Status, target);
        }

        Status = target;
        UpdatedAt = now;
    }
}