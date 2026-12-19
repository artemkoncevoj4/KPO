// PaymentsService.Domain/Exceptions/DomainException.cs
namespace PaymentsService.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}