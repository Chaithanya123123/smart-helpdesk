namespace Helpdesk.Domain.Exceptions;

/// <summary>Thrown when a business rule is broken (for example an illegal status change).</summary>
public class DomainException : Exception
{
    public DomainException() { }
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception innerException) : base(message, innerException) { }
}
