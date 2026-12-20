using OrdersService.Domain.ValueObjects;


namespace OrdersService.Domain.Exceptions;

public abstract class DomainException : Exception
{
    public DomainException(string message) : base(message) {}
}

public sealed class UserIdRequiredException : DomainException
{
    public UserIdRequiredException() : base("user_id is required") { }
}

public sealed class InvalidAmountException : DomainException
{
    public InvalidAmountException() : base("amount must be positive") { }
}

public sealed class InvalidStatusTransitionException : DomainException
{
    public InvalidStatusTransitionException(OrderStatus from, OrderStatus to)
        : base($"invalid status transition: {from} -> {to}") { }
}

public sealed class StatusConflictException : DomainException
{
    public StatusConflictException(OrderStatus current, OrderStatus target)
        : base($"conflicting update: order is already {current}, cannot become {target}") { }
}

public sealed class OrderNotFoundException : DomainException
{
    public OrderNotFoundException(Guid id)
        : base($"no such order: {id}") { }
}