namespace PagueVeloz.Domain.Exceptions;

/// <summary>
/// Exceção específica do domínio para violações de regras de negócio.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }

    public DomainException(string message, Exception innerException)
        : base(message, innerException) { }
}
