namespace MiniTrade.Domain.Exceptions;

/// <summary>
/// Exception thrown when an unexpected domain invariant is violated.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string code, string message) : base(message)
    {
        Code = code;
    }

    public string Code { get; }
}
